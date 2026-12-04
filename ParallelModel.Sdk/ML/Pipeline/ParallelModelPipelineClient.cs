using ParallelModel.Sdk.ML.Pipeline.Models;

namespace ParallelModel.Sdk.ML.Pipeline
{
    public sealed class ParallelModelPipelineClient
    {
        private readonly ParallelModelClient _client;
        private readonly SemaphoreSlim _sendGate = new(1, 1);
        private long? _lastSend;
        public ParallelModelPipelineClient(ParallelModelClient client) =>
            _client = client ?? throw new ArgumentNullException(nameof(client));

        public ParallelModelPipeline Create(PipelineInput input, PipelineOptions options)
        {
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(input.Dataset);
            return new(_client, this, input.ModelId, input.Dataset, options);
        }

        public ParallelModelPipeline Create(Guid modelId, PipelineOptions options) => new(_client, this, modelId, null, options);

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