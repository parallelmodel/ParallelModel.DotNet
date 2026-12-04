using ParallelModel.Sdk.ML.Pipeline.Models;

namespace ParallelModel.Sdk.ML.Pipeline
{
    /// <summary>Creates pipelines and coordinates job submission throttling.</summary>
    public sealed class ParallelModelPipelineClient
    {
        /// <summary>Underlying ParallelModel client used to send requests.</summary>
        private readonly ParallelModelClient _client;
        /// <summary>Semaphore that serializes submission throttling.</summary>
        private readonly SemaphoreSlim _sendGate = new(1, 1);
        /// <summary>Gets the timestamp of the most recent submission used for throttling.</summary>
        private long? _lastSend;
        /// <summary>Initializes a new instance of the ParallelModelPipelineClient class.</summary>
        /// <param name="client">The underlying ParallelModel client.</param>
        public ParallelModelPipelineClient(ParallelModelClient client) =>
            _client = client ?? throw new ArgumentNullException(nameof(client));

        /// <summary>Creates a pipeline for the specified model and configuration.</summary>
        /// <param name="input">The input identifying the model and initial dataset.</param>
        /// <param name="options">The configuration options for the operation.</param>
        /// <returns>The newly created pipeline.</returns>
        public ParallelModelPipeline Create(PipelineInput input, PipelineOptions options)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(input.Dataset);
            return new(_client, this, input.ModelId, input.Dataset, options);
        }

        /// <summary>Creates a pipeline for the specified model and configuration.</summary>
        /// <param name="modelId">The model identifier.</param>
        /// <param name="options">The configuration options for the operation.</param>
        /// <returns>The newly created pipeline.</returns>
        public ParallelModelPipeline Create(Guid modelId, PipelineOptions options) => new(_client, this, modelId, null, options);

        /// <summary>Waits until the configured submission interval has elapsed.</summary>
        /// <param name="interval">The minimum interval between submissions.</param>
        /// <param name="token">The cancellation token for the operation.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        internal async Task WaitForSendAsync(TimeSpan interval, CancellationToken token)
        {
            await _sendGate.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (_lastSend is long last)
                {
                    var delay = interval - System.Diagnostics.Stopwatch.GetElapsedTime(last);
                    if (delay > TimeSpan.Zero)
                        await Task.Delay(delay, token).ConfigureAwait(false);
                }
                token.ThrowIfCancellationRequested();
                _lastSend = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            finally { _sendGate.Release(); }
        }
    }
}