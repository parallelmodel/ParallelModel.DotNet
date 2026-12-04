using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Pipeline.Models;
using System.Diagnostics;
using System.Text.Json;

namespace ParallelModel.Sdk.ML.Pipeline.Internal
{
    /// <summary>Maintains execution state, job results, response events and callbacks for a pipeline run.</summary>
    /// <param name="client">The underlying ParallelModel client.</param>
    /// <param name="owner">The pipeline client that coordinates execution.</param>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="options">The configuration options for the operation.</param>
    /// <param name="global">The optional callbacks for the pipeline run.</param>
    /// <param name="token">The cancellation token for the operation.</param>
    internal sealed class RunContext(ParallelModelClient client, ParallelModelPipelineClient owner,
        Guid modelId, PipelineOptions options, PipelineCallbacks? global, CancellationToken token)
    {
        /// <summary>Gets the underlying SDK client used during execution.</summary>
        internal ParallelModelClient Client { get; } = client;
        /// <summary>Gets the identifier of the ParallelModel model.</summary>
        internal Guid ModelId { get; } = modelId;
        /// <summary>Gets or sets the dataset reference associated with the pipeline.</summary>
        internal PipelineDatasetReference? Dataset { get; set; }
        /// <summary>Gets or sets the metadata collected by inspecting the dataset.</summary>
        internal PipelineDatasetMetadata? DatasetMetadata { get; set; }
        /// <summary>Gets or sets the prediction response produced by the pipeline.</summary>
        internal JsonElement? Prediction { get; set; }
        /// <summary>Gets the configuration used for the pipeline run.</summary>
        internal PipelineOptions Options { get; } = options;
        /// <summary>Gets the identifier of the pipeline run.</summary>
        internal Guid RunId { get; } = Guid.NewGuid();
        /// <summary>Gets the cancellation token for the pipeline run.</summary>
        internal CancellationToken Token { get; } = token;
        /// <summary>Gets or sets the current training and test artifact references.</summary>
        internal PipelinePartitionSet? Partitions
        {
            get; set;
        }
        /// <summary>Gets or sets the reference to the trained model produced by the pipeline.</summary>
        internal PipelineModelReference? Model
        {
            get; set;
        }
        /// <summary>Gets or sets the failure recorded for the pipeline run.</summary>
        internal PipelineFailure? Failure
        {
            get; private set;
        }
        /// <summary>Steps recorded or configured for the pipeline run.</summary>
        internal readonly List<PipelineStepResult> Steps = [];
        /// <summary>Gets or sets the jobs recorded for the pipeline step.</summary>
        internal List<PipelineJobResult> Jobs { get; private set; } = [];
        /// <summary>Gets or sets the descriptor for the current pipeline step.</summary>
        internal StepDescriptor Step { get; private set; } = null!;
        /// <summary>Gets or sets the index of the pipeline step.</summary>
        internal int Index
        {
            get; private set;
        }
        /// <summary>Gets the name assigned to the pipeline step.</summary>
        internal string Name => $"{Index:00}-{Step.Module}";
        /// <summary>Gets the encryption key reference selected for the current step output.</summary>
        internal string OutputKeyReference => options.StepOutputKeyReferences?.GetValueOrDefault(Name) ?? options.DefaultOutputKeyReference;
        /// <summary>Resolves an encryption key from its reference.</summary>
        /// <param name="reference">The reference used to resolve an encryption key.</param>
        /// <returns>The resolved encryption key.</returns>
        internal string Key(string reference) => options.ResolveEncryptionKey(reference) is { } value && !string.IsNullOrWhiteSpace(value)
            ? value : throw new InvalidOperationException("Encryption key resolver returned an empty key.");
        /// <summary>Constructs the output artifact name for the current step and partition.</summary>
        /// <param name="partition">The dataset partition associated with the operation.</param>
        /// <returns>The generated output name.</returns>
        internal string OutputName(PipelinePartition partition) => $"pipeline-{RunId:N}-{Name}-{partition}.zip";
        /// <summary>Gets the counter used to sequence pipeline response events.</summary>
        private long _sequence;

        /// <summary>Executes a pipeline step and records its outcome.</summary>
        /// <param name="step">The step descriptor to execute.</param>
        /// <param name="index">The index of the step.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        internal async Task ExecuteAsync(StepDescriptor step, int index)
        {
            Step = step;
            Index = index;
            Jobs = [];
            Failure = null;
            try
            {
                Token.ThrowIfCancellationRequested();
                await step.Execute(this).ConfigureAwait(false);
                var result = SnapshotStep(PipelineExecutionStatus.Succeeded);
                if (global?.OnStepCompleted is { } all)
                    await all(result, Token).ConfigureAwait(false);
                if (step.Callbacks?.OnStepCompleted is { } local)
                    await local(result, Token).ConfigureAwait(false);
                Token.ThrowIfCancellationRequested();
                Steps.Add(result);
            }
            catch (Exception ex)
            {
                if (Failure is null)
                    await ReportAsync(new(RunId, Index, Step.Module, PipelinePartition.Both, null, null, 1, false, ex)).ConfigureAwait(false);
                Steps.Add(SnapshotStep(Token.IsCancellationRequested ? PipelineExecutionStatus.Cancelled : PipelineExecutionStatus.Failed));
                throw;
            }
        }

        /// <summary>Captures the current state of a pipeline step.</summary>
        /// <param name="status">The reported execution status.</param>
        /// <returns>The resulting pipeline step result.</returns>
        private PipelineStepResult SnapshotStep(PipelineExecutionStatus status) => new(Index, Name, Step.Module, Step.Algorithm,
            status, Freeze(Jobs), status == PipelineExecutionStatus.Succeeded ? Partitions : null,
            status == PipelineExecutionStatus.Succeeded ? Model : null,
            status == PipelineExecutionStatus.Succeeded && Model is not null && Options.Mode == PipelineMode.Training && Options.ConfirmTrainingEvaluationContract)
        {
            Dataset = Dataset,
            DatasetMetadata = DatasetMetadata,
            Prediction = Prediction
        };

        /// <summary>Copies the supplied sequence into a read-only collection.</summary>
        /// <typeparam name="T">The type to deserialize from JSON.</typeparam>
        /// <param name="list">The sequence to copy into a read-only collection.</param>
        /// <returns>A read-only copy of the supplied sequence.</returns>
        internal static IReadOnlyList<T> Freeze<T>(IEnumerable<T> list) => Array.AsReadOnly(list.ToArray());

        /// <summary>Reports a pipeline failure through the configured callbacks.</summary>
        /// <param name="failure">The failure to report.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task ReportAsync(PipelineFailure failure)
        {
            if (!failure.WillRetry)
                Failure = failure;
            foreach (var observer in new[] { global?.OnError, Step.Callbacks?.OnError })
                if (observer is not null)
                    try
                    {
                        await observer(failure, Token).ConfigureAwait(false);
                    }
                    catch { }
        }

        /// <summary>Dispatches a response event to the configured callbacks.</summary>
        /// <param name="response">The response or event to process.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task DispatchAsync(PipelineResponseEvent response)
        {
            foreach (var handler in new[] { global?.OnResponse, global?.For(response.Operation), Step.Callbacks?.OnResponse, Step.Callbacks?.For(response.Operation) })
            {
                Token.ThrowIfCancellationRequested();
                if (handler is not null)
                    await handler(response, Token).ConfigureAwait(false);
            }
        }

        // Direct operations share the same response events, callback routing and failure reporting.
        /// <summary>Executes and reports a direct API operation.</summary>
        /// <typeparam name="T">The type to deserialize from JSON.</typeparam>
        /// <param name="operation">The pipeline operation associated with the request or callback.</param>
        /// <param name="partition">The dataset partition associated with the operation.</param>
        /// <param name="inputs">The identifiers of the input blobs.</param>
        /// <param name="request">The delegate that performs the API operation.</param>
        /// <param name="responseProjection">An optional function that projects the response before reporting it.</param>
        /// <param name="validate">An optional action that validates the response.</param>
        /// <param name="throttle">Whether submission throttling is applied.</param>
        /// <returns>A task that returns the operation result.</returns>
        internal async Task<T> RunDirectAsync<T>(PipelineOperation operation, PipelinePartition partition,
            IReadOnlyList<Guid> inputs, Func<CancellationToken, Task<T>> request,
            Func<T, object>? responseProjection = null, Action<T>? validate = null, bool throttle = false)
        {
            var responses = new List<PipelineResponseEvent>();
            try
            {
                Token.ThrowIfCancellationRequested();
                if (throttle) await owner.WaitForSendAsync(options.MinSendInterval, Token).ConfigureAwait(false);
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(Token);
                deadline.CancelAfter(options.ApiTimeout);
                T result;
                try { result = await request(deadline.Token).ConfigureAwait(false); }
                catch (OperationCanceledException ex) when (!Token.IsCancellationRequested && deadline.IsCancellationRequested)
                { throw new TimeoutException($"{operation} request timed out.", ex); }
                var ev = new PipelineResponseEvent(RunId, Index, Name, Step.Module, Step.Algorithm, partition,
                    ModelId, null, operation, ++_sequence, 1, null, null, DateTimeOffset.UtcNow,
                    responseProjection is null ? (object)result! : responseProjection(result));
                responses.Add(ev);
                try { await DispatchAsync(ev).ConfigureAwait(false); }
                catch (Exception ex) when (!Token.IsCancellationRequested) { throw new PipelineObserverException(ex); }
                validate?.Invoke(result);
                Token.ThrowIfCancellationRequested();
                Jobs.Add(new(null, partition, Freeze(inputs), PipelineExecutionStatus.Succeeded,
                    Freeze(responses), [], []));
                return result;
            }
            catch (Exception ex)
            {
                var failure = new PipelineFailure(RunId, Index, Step.Module, partition, operation, null, 1, false, ex);
                Jobs.Add(new(null, partition, Freeze(inputs), Token.IsCancellationRequested ? PipelineExecutionStatus.Cancelled : PipelineExecutionStatus.Failed,
                    Freeze(responses), [], [failure]));
                await ReportAsync(failure).ConfigureAwait(false);
                throw;
            }
        }

        /// <summary>Submits and monitors a pipeline job and extracts its required artifacts.</summary>
        /// <param name="partition">The dataset partition associated with the operation.</param>
        /// <param name="inputs">The identifiers of the input blobs.</param>
        /// <param name="operations">The delegates used to execute the job operations.</param>
        /// <param name="classify">The function that assigns a role and partition to an artifact path.</param>
        /// <param name="requiredRoles">The artifact roles that must be present.</param>
        /// <param name="extractAuxiliary">Whether auxiliary artifacts are extracted.</param>
        /// <returns>A task that returns the operation result.</returns>
        internal async Task<PipelineJobResult> RunJobAsync(PipelinePartition partition, IReadOnlyList<Guid> inputs,
            JobOperations operations, Func<string, (string Role, PipelinePartition Partition)> classify,
            string[] requiredRoles, bool extractAuxiliary = true)
        {
            var responses = new List<PipelineResponseEvent>();
            var artifacts = new List<PipelineExtractedArtifact>();
            var failures = new List<PipelineFailure>();
            Guid? jobId = null;
            PipelineOperation? current = PipelineOperation.Send;
            int attempt = 1;
            try
            {
                await owner.WaitForSendAsync(options.MinSendInterval, Token).ConfigureAwait(false);
                await Call(PipelineOperation.Send, operations.Send, options.ApiTimeout, capture: json => jobId = PipelineArtifactResolver.Id(json, "job_id", "jobId")).ConfigureAwait(false);
                var id = jobId!.Value;
                long statusStart = Stopwatch.GetTimestamp();
                for (int poll = 1; ; poll++)
                {
                    var statusJson = await ReadWithRetry(PipelineOperation.Status, ct => operations.Status(id, ct), statusStart, options.StatusTimeout, int.MaxValue, poll).ConfigureAwait(false);
                    string status = PipelineArtifactResolver.Status(statusJson);
                    if (status is "success" or "succeeded" or "completed")
                        break;
                    if (status is "error" or "failed" or "cancelled" or "canceled" or "deadletter" or "dead-letter" or "dead-lettered" or "deadlettered" or "dead_letter" or "dead_lettered")
                    {
                        var terminal = new InvalidOperationException($"Remote job {id} ended with status '{status}'.");
                        try
                        {
                            await Call(PipelineOperation.Logs, ct => operations.Logs(id, ct), options.ApiTimeout < options.LogTimeout ? options.ApiTimeout : options.LogTimeout).ConfigureAwait(false);
                        }
                        catch when (!Token.IsCancellationRequested) { }
                        current = PipelineOperation.Status;
                        throw terminal;
                    }
                    await Delay(statusStart, options.StatusTimeout).ConfigureAwait(false);
                }
                try
                {
                    _ = PipelineArtifactResolver.Payload(await ReadWithRetry(PipelineOperation.Logs, ct => operations.Logs(id, ct), Stopwatch.GetTimestamp(), options.LogTimeout, options.LogMaxAttempts).ConfigureAwait(false));
                }
                catch (Exception ex) when (!Token.IsCancellationRequested && IsTransient(ex))
                {
                    var warning = new PipelineFailure(RunId, Index, Step.Module, partition, PipelineOperation.Logs, id, attempt, false, ex);
                    failures.Add(warning);
                    await ReportAsync(warning).ConfigureAwait(false);
                    Failure = null;
                }
                var result = await ReadWithRetry(PipelineOperation.Result, ct => operations.Result(id, ct), Stopwatch.GetTimestamp(), options.ResultTimeout, int.MaxValue).ConfigureAwait(false);
                var paths = PipelineArtifactResolver.Paths(result);
                foreach (var role in requiredRoles)
                    if (paths.Count(path => classify(path).Role == role) != 1)
                        throw new InvalidOperationException($"Expected exactly one '{role}' artifact in result.");
                foreach (var path in paths)
                {
                    var info = classify(path);
                    if (!extractAuxiliary && !requiredRoles.Contains(info.Role)) continue;
                    await Call(PipelineOperation.Extract, ct => operations.Extract(id, path, ct),
                        options.ExtractTimeout < options.ApiTimeout ? options.ExtractTimeout : options.ApiTimeout,
                        artifactPath: path, eventPartition: info.Partition, capture: json =>
                        {
                            Guid blob = PipelineArtifactResolver.Id(json, "uploaded_blob_id", "uploadedBlobId");
                            PipelineArtifactResolver.CheckExtract(json);
                            artifacts.Add(new(blob, path, info.Role, OutputKeyReference, id, info.Partition));
                        }).ConfigureAwait(false);
                }
                var completed = SnapshotJob(PipelineExecutionStatus.Succeeded);
                Jobs.Add(completed);
                return completed;
            }
            catch (Exception ex)
            {
                var failure = new PipelineFailure(RunId, Index, Step.Module, partition, current, jobId, attempt, false, ex);
                failures.Add(failure);
                Jobs.Add(SnapshotJob(Token.IsCancellationRequested ? PipelineExecutionStatus.Cancelled : PipelineExecutionStatus.Failed));
                await ReportAsync(failure).ConfigureAwait(false);
                throw;
            }

            PipelineJobResult SnapshotJob(PipelineExecutionStatus state) => new(jobId, partition, Freeze(inputs), state, Freeze(responses), Freeze(artifacts), Freeze(failures));
            async Task<JsonElement> Call(PipelineOperation operation, Func<CancellationToken, Task<object>> request, TimeSpan timeout,
                int requestAttempt = 1, int? poll = null, string? artifactPath = null, PipelinePartition? eventPartition = null, Action<JsonElement>? capture = null)
            {
                current = operation;
                attempt = requestAttempt;
                Token.ThrowIfCancellationRequested();
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(Token);
                deadline.CancelAfter(timeout);
                object response;
                try
                {
                    response = await request(deadline.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException ex) when (!Token.IsCancellationRequested && deadline.IsCancellationRequested)
                {
                    throw new TimeoutException($"{operation} request timed out.", ex);
                }
                JsonElement json = default;
                Exception? routingError = null;
                try
                {
                    json = PipelineArtifactResolver.Snapshot(response);
                    capture?.Invoke(json);
                }
                catch (Exception ex) { routingError = ex; }
                var ev = new PipelineResponseEvent(RunId, Index, Name, Step.Module, Step.Algorithm, eventPartition ?? partition,
                    ModelId, jobId, operation, ++_sequence, requestAttempt, poll, artifactPath, DateTimeOffset.UtcNow, response);
                responses.Add(ev);
                try
                {
                    await DispatchAsync(ev).ConfigureAwait(false);
                }
                catch (Exception ex) when (!Token.IsCancellationRequested) { throw new PipelineObserverException(ex); }
                if (routingError is not null)
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(routingError).Throw();
                Token.ThrowIfCancellationRequested();
                return json;
            }
            async Task<JsonElement> ReadWithRetry(PipelineOperation operation, Func<CancellationToken, Task<object>> request,
                long start, TimeSpan duration, int maxAttempts, int? poll = null)
            {
                for (int i = 1; ; i++)
                {
                    current = operation;
                    attempt = i;
                    var remaining = duration - Stopwatch.GetElapsedTime(start);
                    if (remaining <= TimeSpan.Zero)
                        throw new TimeoutException($"{operation} deadline expired.");
                    try
                    {
                        return await Call(operation, request, remaining < options.ApiTimeout ? remaining : options.ApiTimeout, i, poll).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!Token.IsCancellationRequested && i < maxAttempts && IsTransient(ex) && Stopwatch.GetElapsedTime(start) < duration)
                    {
                        var retry = new PipelineFailure(RunId, Index, Step.Module, partition, operation, jobId, i, true, ex);
                        failures.Add(retry);
                        await ReportAsync(retry).ConfigureAwait(false);
                        await Delay(start, duration).ConfigureAwait(false);
                    }
                }
            }
            async Task Delay(long start, TimeSpan duration)
            {
                var remaining = duration - Stopwatch.GetElapsedTime(start);
                if (remaining <= TimeSpan.Zero)
                    throw new TimeoutException($"{current} deadline expired.");
                await Task.Delay(remaining < options.PollingInterval ? remaining : options.PollingInterval, Token).ConfigureAwait(false);
            }
        }

        /// <summary>Determines whether the exception represents a retryable failure.</summary>
        /// <param name="ex">The exception to inspect.</param>
        /// <returns>True if the specified condition is met; otherwise, false.</returns>
        private static bool IsTransient(Exception ex) => ex is ParallelModelApiException api
            ? (int)api.StatusCode == 404
                ? !(api.Detail ?? string.Empty).Contains("job failed", StringComparison.OrdinalIgnoreCase)
                : (int)api.StatusCode is 408 or 409 or 429 or >= 500
            : ex is HttpRequestException or TimeoutException or ParallelModelTransportException or TaskCanceledException;

        /// <summary>Wraps an exception raised by a pipeline callback.</summary>
        /// <param name="inner">The underlying callback exception.</param>
        private sealed class PipelineObserverException(Exception inner) : Exception("Pipeline callback failed.", inner)
        {
        }
    }
}