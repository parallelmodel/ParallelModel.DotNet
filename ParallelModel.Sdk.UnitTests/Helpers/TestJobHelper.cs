using ParallelModel.Sdk.Exceptions;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers
{
    internal static class TestJobHelper
    {
        internal static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(90);
        internal static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
        internal static readonly TimeSpan SendSpacing = TimeSpan.FromSeconds(12);
        internal static readonly SemaphoreSlim SendGate = new(1, 1);
        internal static DateTimeOffset _previousSend = DateTimeOffset.MinValue;
        internal static async Task<T> RetryAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(2);
            for (; ; )
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    return await action();
                }
                catch (ParallelModelApiException parallelModelApiException) when (IsTransient(parallelModelApiException) && DateTimeOffset.UtcNow < deadline)
                {
                    await Task.Delay(PollInterval, cancellationToken);
                }
            }
        }



        internal static string RequireArtifact(IEnumerable<string>? artifacts, string filename) =>
            artifacts?.FirstOrDefault(path =>
                Path.GetFileName(path.Replace('\\', '/')).Equals(filename,
                    StringComparison.OrdinalIgnoreCase))
            ?? throw new JsonException($"Result did not list required artifact '{filename}'.");

        internal static string RequireResponseString(object response, string name)
        {
            using JsonDocument json = JsonDocument.Parse(JsonSerializer.Serialize(response));
            string normalized = name.Replace("_", "");
            if (json.RootElement.ValueKind == JsonValueKind.Object)
                foreach (JsonProperty property in json.RootElement.EnumerateObject())
                    if (property.Name.Replace("_", "").Equals(normalized, StringComparison.OrdinalIgnoreCase)
                        && property.Value.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(property.Value.GetString()))
                        return property.Value.GetString()!;
            throw new JsonException($"Response did not contain string field '{name}'.");
        }

        internal static IEnumerable<string> EnumerateArtifactPaths(JsonElement root)
        {
            if (root.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty prop in root.EnumerateObject())
                {
                    string normalizedPropertyName = new string(prop.Name.Where(char.IsLetterOrDigit)
                        .Select(char.ToLowerInvariant).ToArray());
                    if (normalizedPropertyName == "artifactfiles" && prop.Value.ValueKind == JsonValueKind.Array)
                        foreach (JsonElement item in prop.Value.EnumerateArray())
                            if (item.ValueKind == JsonValueKind.String &&
                                !string.IsNullOrWhiteSpace(item.GetString()))
                                yield return item.GetString()!;
                    if (prop.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                        foreach (string value in EnumerateArtifactPaths(prop.Value))
                            yield return value;
                }
            }
            else if (root.ValueKind == JsonValueKind.Array)
                foreach (JsonElement item in root.EnumerateArray())
                    foreach (string value in EnumerateArtifactPaths(item))
                        yield return value;
        }

        internal static bool IsSuccess(string? value) => value is not null &&
            (value.Equals("success", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("succeeded", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("completed", StringComparison.OrdinalIgnoreCase));

        internal static bool IsFailed(string? value) => value is not null &&
            (value.Equals("error", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("failed", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("cancelled", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("deadletter", StringComparison.OrdinalIgnoreCase) ||
             value.Equals("dead-lettered", StringComparison.OrdinalIgnoreCase));

        internal static bool IsTransient(ParallelModelApiException ex) =>
            (int)ex.StatusCode is 404 or 408 or 409 or 429 or >= 500;

        internal static async Task WaitToSendAsync(CancellationToken cancellationToken)
        {
            await SendGate.WaitAsync(cancellationToken);
            try
            {
                TimeSpan remaining = _previousSend + SendSpacing - DateTimeOffset.UtcNow;
                if (remaining > TimeSpan.Zero)
                    await Task.Delay(remaining, cancellationToken);
                _previousSend = DateTimeOffset.UtcNow;
            }
            finally { SendGate.Release(); }
        }
        internal static async Task CompleteAsync(JsonElement sendResponse, string algorithm, string[] requiredArtifacts,
            Func<Guid, Task<JsonElement>> getStatusAsync, Func<Guid, Task<JsonElement>> getLogAsync,
            Func<Guid, Task<JsonElement>> getResultAsync, Func<Guid, string, Task<JsonElement>> extractAsync,
            Func<Guid, Guid, Task<byte[]>> downloadAsync, Func<Guid, Guid, string, Task> onArtifactAsync,
            TestResponseWriterHelper.ScopedRunLog runLog, CancellationToken cancellationToken)
        {
            Func<string, object, Task> SaveAsync = runLog.SaveAsync;
            await SaveAsync("send-response", sendResponse);
            Assert.Equal("published", RequireResponseString(sendResponse, "status"));
            Guid jobId = Guid.Parse(RequireResponseString(sendResponse, "job_id"));
            Assert.NotEqual(Guid.Empty, jobId);

            DateTimeOffset statusDeadline = DateTimeOffset.UtcNow.AddMinutes(10);
            for (; ; )
            {
                JsonElement statusResponse = await RetryAsync(() => getStatusAsync(jobId), cancellationToken);
                await SaveAsync("status-response", statusResponse);
                string status = RequireResponseString(statusResponse, "status");
                if (IsSuccess(status))
                    break;
                if (IsFailed(status))
                    throw new InvalidOperationException($"{algorithm} job {jobId} failed: {statusResponse}");
                if (DateTimeOffset.UtcNow >= statusDeadline)
                    throw new TimeoutException($"Job {jobId} did not finish.");
                await Task.Delay(PollInterval, cancellationToken);
            }

            DateTimeOffset logsDeadline = DateTimeOffset.UtcNow.AddMinutes(2.5);
            for (; ; )
            {
                try
                {
                    JsonElement logResponse = await getLogAsync(jobId);
                    await SaveAsync("logs-response", logResponse);
                    if (logResponse.ValueKind == JsonValueKind.Array && logResponse.GetArrayLength() > 0)
                        break;
                }
                catch (ParallelModelApiException parallelModelApiException) when (IsTransient(parallelModelApiException))
                {
                    await SaveAsync("logs-retry", new
                    {
                        parallelModelApiException.Message
                    });
                }
                if (DateTimeOffset.UtcNow >= logsDeadline)
                {
                    await SaveAsync("logs-unavailable", new
                    {
                        jobId,
                        message = "No logs available before deadline; continuing to result."
                    });
                    break;
                }
                await Task.Delay(PollInterval, cancellationToken);
            }

            JsonElement resultResponse = await RetryAsync(() => getResultAsync(jobId), cancellationToken);
            await SaveAsync("result-response", resultResponse);
            string[] artifactPaths = EnumerateArtifactPaths(resultResponse).Distinct(StringComparer.Ordinal).ToArray();
            foreach (string requiredArtifact in requiredArtifacts)
                RequireArtifact(artifactPaths, requiredArtifact);
            foreach (string artifactPath in artifactPaths)
            {
                JsonElement extractResponse = await RetryAsync(() => extractAsync(jobId, artifactPath), cancellationToken);
                await SaveAsync("extract-response", extractResponse);
                Guid blobId = Guid.Parse(RequireResponseString(extractResponse, "uploaded_blob_id"));
                Assert.NotEqual(Guid.Empty, blobId);
                byte[] artifactBytes = await RetryAsync(() => downloadAsync(jobId, blobId), cancellationToken);
                Assert.NotEmpty(artifactBytes);
                string localArtifactPath = await runLog.SaveArtifactAsync(artifactPath, artifactBytes);
                await SaveAsync("download-response", new
                {
                    blobId,
                    artifactPath,
                    localArtifactPath,
                    sizeBytes = artifactBytes.Length
                });

                await onArtifactAsync(jobId, blobId, artifactPath);
            }
        }
    }
}
