using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Pipeline.Models;
using System.Diagnostics;
using System.Text.Json;

namespace ParallelModel.Sdk.ML.Pipeline.Internal
{
    internal sealed class RunContext(ParallelModelClient client, ParallelModelPipelineClient owner,
        Guid modelId, PipelineOptions options, PipelineCallbacks? global, CancellationToken token)
    {
        internal ParallelModelClient Client { get; } = client;
        internal Guid ModelId { get; } = modelId;
        internal PipelineDatasetReference? Dataset { get; set; }
        internal PipelineDatasetMetadata? DatasetMetadata { get; set; }
        internal JsonElement? Prediction { get; set; }
        internal PipelineOptions Options { get; } = options;
        internal Guid RunId { get; } = Guid.NewGuid();
        internal CancellationToken Token { get; } = token;
        internal PipelinePartitionSet? Partitions
        {
            get; set;
        }
        internal PipelineModelReference? Model
        {
            get; set;
        }
        internal PipelineFailure? Failure
        {
            get; private set;
        }
        internal readonly List<PipelineStepResult> Steps = [];
        internal List<PipelineJobResult> Jobs { get; private set; } = [];
        internal StepDescriptor Step { get; private set; } = null!;
        internal int Index
        {
            get; private set;
        }
        internal string Name => $"{Index:00}-{Step.Module}";
        internal string OutputKeyReference => options.StepOutputKeyReferences?.GetValueOrDefault(Name) ?? options.DefaultOutputKeyReference;
        internal string Key(string reference) => options.ResolveEncryptionKey(reference) is { } value && !string.IsNullOrWhiteSpace(value)
            ? value : throw new InvalidOperationException("Encryption key resolver returned an empty key.");
        internal string OutputName(PipelinePartition partition) => $"pipeline-{RunId:N}-{Name}-{partition}.zip";
        private long _sequence;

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

        private PipelineStepResult SnapshotStep(PipelineExecutionStatus status) => new(Index, Name, Step.Module, Step.Algorithm,
            status, Freeze(Jobs), status == PipelineExecutionStatus.Succeeded ? Partitions : null,
            status == PipelineExecutionStatus.Succeeded ? Model : null,
            status == PipelineExecutionStatus.Succeeded && Model is not null && Options.Mode == PipelineMode.Training && Options.ConfirmTrainingEvaluationContract)
        {
            Dataset = Dataset,
            DatasetMetadata = DatasetMetadata,
            Prediction = Prediction
        };

        internal static IReadOnlyList<T> Freeze<T>(IEnumerable<T> list) => Array.AsReadOnly(list.ToArray());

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

        private static bool IsTransient(Exception ex) => ex is ParallelModelApiException api
            ? (int)api.StatusCode == 404
                ? !(api.Detail ?? string.Empty).Contains("job failed", StringComparison.OrdinalIgnoreCase)
                : (int)api.StatusCode is 408 or 409 or 429 or >= 500
            : ex is HttpRequestException or TimeoutException or ParallelModelTransportException or TaskCanceledException;

        private sealed class PipelineObserverException(Exception inner) : Exception("Pipeline callback failed.", inner)
        {
        }
    }
}