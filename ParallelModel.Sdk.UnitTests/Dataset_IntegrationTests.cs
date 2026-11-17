using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests
{
    public sealed class Dataset_IntegrationTests
    {
        private static readonly SemaphoreSlim semaphoreSlim = new SemaphoreSlim(1, 1);
        private static readonly TimeSpan MinimumSendInterval = TimeSpan.FromSeconds(12);
        private static DateTimeOffset _lastSendStartedAt = DateTimeOffset.MinValue;

        [Theory]
        [MemberData(nameof(DatasetRequests))]
        public async Task Send(
            string name,
            ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams> datasetJobRequest)
        {
            string testName = $"Send-{name}";
            TestEnvironmentHelper.LoadEnvIfAvailable();
            SaveRequest(testName, datasetJobRequest);
            ParallelModelClient parallelModelClient = new(new DefaultParallelModelAuthenticationOptions
            {
                Region = TestEnvironmentHelper.Required("PARALLELMODEL_REGION"),
                ClientId = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
                ClientSecret = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
                Timeout = TimeSpan.FromSeconds(90),
                AutoRefreshToken = true,
                RefreshBeforeExpiry = TimeSpan.FromMinutes(2),
                RetryOnUnauthorized = true,
                MaxRetries = 3
            });
            try
            {
                CancellationToken cancellationToken = TestContext.Current.CancellationToken;
                await WaitForSendSlotAsync(cancellationToken);
                ParallelModelDatasetSendResponseModel<ScikitLearnDatasetAlgorithmParams> sendResponse =
                    await parallelModelClient.DatasetClient.SendAsync(
                        modelId: TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID"),
                        request: datasetJobRequest,
                        computeSize: TestEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE"),
                        outputEncryptionKey: TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1"),
                        timeout: TimeSpan.FromSeconds(300),
                        cancellationToken: cancellationToken);
                SaveResponse(testName, sendResponse);
                Assert.Equal("published", sendResponse.Status);
                Assert.NotEqual(Guid.Empty, sendResponse.JobId);
                Assert.Equal("pm.topic.ml.datasets", sendResponse.Topic);
            }
            catch (Exception exception)
            {
                SaveError(testName, exception);
                throw;
            }
        }

        [Theory]
        [MemberData(nameof(DatasetRequests))]
        public async Task SendStatusCancelStatus(
            string name,
            ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams> datasetJobRequest)
        {
            string testName = $"SendStatusCancelStatus-{name}";
            TestEnvironmentHelper.LoadEnvIfAvailable();
            SaveRequest(testName, datasetJobRequest);
            ParallelModelClient parallelModelClient = new(new DefaultParallelModelAuthenticationOptions
            {
                Region = TestEnvironmentHelper.Required("PARALLELMODEL_REGION"),
                ClientId = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
                ClientSecret = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
                Timeout = TimeSpan.FromSeconds(90)
            });
            try
            {
                CancellationToken cancellationToken = TestContext.Current.CancellationToken;
                Guid modelId = TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
                string computeSize = TestEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
                await WaitForSendSlotAsync(cancellationToken);
                ParallelModelDatasetSendResponseModel<ScikitLearnDatasetAlgorithmParams> sendResponse =
                    await parallelModelClient.DatasetClient.SendAsync(
                        modelId: modelId,
                        request: datasetJobRequest,
                        computeSize: computeSize,
                        outputEncryptionKey: TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1"),
                        timeout: TimeSpan.FromSeconds(300),
                        cancellationToken: cancellationToken);
                SaveResponse($"{testName}-send", sendResponse);
                Assert.Equal("published", sendResponse.Status);
                Assert.NotEqual(Guid.Empty, sendResponse.JobId);
                Assert.Equal("pm.topic.ml.datasets", sendResponse.Topic);
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                ParallelModelDatasetStatusResponseModel firstStatusResponse =
                    await parallelModelClient.DatasetClient.StatusAsync(
                        modelId: modelId,
                        jobId: sendResponse.JobId,
                        computeSize: computeSize,
                        timeout: TimeSpan.FromSeconds(300),
                        cancellationToken: cancellationToken);
                SaveResponse($"{testName}-status-before-cancel", firstStatusResponse);
                await Task.Delay(TimeSpan.FromSeconds(10), cancellationToken);
                ParallelModelDatasetCancelResponseModel cancelResponse;
                try
                {
                    cancelResponse = await parallelModelClient.DatasetClient.CancelAsync(
                        modelId: modelId,
                        jobId: sendResponse.JobId,
                        computeSize: computeSize,
                        timeout: TimeSpan.FromSeconds(300),
                        cancellationToken: cancellationToken);
                }
                catch (ParallelModelApiException exception)
                {
                    cancelResponse = new ParallelModelDatasetCancelResponseModel.Error
                    {
                        StatusCode = (int)exception.StatusCode,
                        Ok = false,
                        ErrorCode = exception.ErrorCode,
                        Detail = exception.Detail ?? string.Empty,
                        TraceId = exception.TraceId
                    };
                }
                SaveResponse($"{testName}-cancel", cancelResponse);
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
                ParallelModelDatasetStatusResponseModel finalStatusResponse =
                    await parallelModelClient.DatasetClient.StatusAsync(
                        modelId: modelId,
                        jobId: sendResponse.JobId,
                        computeSize: computeSize,
                        timeout: TimeSpan.FromSeconds(300),
                        cancellationToken: cancellationToken);
                SaveResponse($"{testName}-status-after-cancel", finalStatusResponse);
                ParallelModelDatasetStatusResponseModel.Success statusBeforeCancel =
                    Assert.IsType<ParallelModelDatasetStatusResponseModel.Success>(firstStatusResponse);
                Assert.Equal(sendResponse.JobId, statusBeforeCancel.JobId);
                Assert.Equal(sendResponse.Topic, statusBeforeCancel.Topic);
                ParallelModelDatasetStatusResponseModel.Success statusAfterCancel =
                    Assert.IsType<ParallelModelDatasetStatusResponseModel.Success>(finalStatusResponse);
                Assert.Equal(sendResponse.JobId, statusAfterCancel.JobId);
                Assert.Equal(sendResponse.Topic, statusAfterCancel.Topic);
                switch (cancelResponse)
                {
                    case ParallelModelDatasetCancelResponseModel.Success cancelled:
                        Assert.Equal("cancelled", cancelled.Status);
                        Assert.Equal(sendResponse.JobId, cancelled.JobId);
                        Assert.Equal(sendResponse.Topic, cancelled.Topic);
                        break;
                    case ParallelModelDatasetCancelResponseModel.Error cancelError:
                        Assert.True(
                            cancelError.StatusCode is 404 or 409,
                            $"Unexpected cancel response for '{name}': " +
                            $"HTTP {cancelError.StatusCode}, " +
                            $"code={cancelError.ErrorCode ?? "(none)"}, " +
                            $"detail={cancelError.Detail ?? "(none)"}");
                        break;

                    default:
                        Assert.Fail(
                            $"Unexpected cancellation response type for '{name}': " +
                            cancelResponse.GetType().FullName);
                        break;
                }
            }
            catch (Exception exception)
            {
                SaveError(testName, exception);
                throw;
            }
        }

        [Theory]
        [MemberData(nameof(DatasetRequests))]
        public async Task SendStatusLogResultDownload(
            string name,
            ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams> datasetJobRequest)
        {
            string testName = $"SendStatusLogResult-{name}";
            int fileNumber = 0;
            string NextFileName(string stage) => $"{testName}-{++fileNumber:000}-{stage}";
            TestEnvironmentHelper.LoadEnvIfAvailable();
            SaveRequest($"{testName}-{++fileNumber:000}", datasetJobRequest);
            ParallelModelClient parallelModelClient = new(new DefaultParallelModelAuthenticationOptions
            {
                Region = TestEnvironmentHelper.Required("PARALLELMODEL_REGION"),
                ClientId = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
                ClientSecret = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
                Timeout = TimeSpan.FromSeconds(90)
            });
            bool thrownApiErrorSaved = false;
            try
            {
                CancellationToken cancellationToken = TestContext.Current.CancellationToken;
                Guid modelId = TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
                string computeSize = TestEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
                string encryptionKey = TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");
                TimeSpan apiTimeout = TimeSpan.FromSeconds(300);
                TimeSpan pollingInterval = TimeSpan.FromSeconds(30);

                // 1. Send (keep the existing 5-per-minute send throttle).
                await WaitForSendSlotAsync(cancellationToken);
                ParallelModelDatasetSendResponseModel<ScikitLearnDatasetAlgorithmParams> sendResponse =
                    await parallelModelClient.DatasetClient.SendAsync(
                        modelId: modelId,
                        request: datasetJobRequest,
                        computeSize: computeSize,
                        outputEncryptionKey: encryptionKey,
                        timeout: apiTimeout,
                        cancellationToken: cancellationToken);
                SaveWorkflowResponse(NextFileName("response"), sendResponse);
                Assert.Equal("published", sendResponse.Status);
                Assert.NotEqual(Guid.Empty, sendResponse.JobId);
                Assert.Equal("pm.topic.ml.datasets", sendResponse.Topic);
                Guid jobId = sendResponse.JobId;
                DateTimeOffset statusDeadline = DateTimeOffset.UtcNow
                    .AddSeconds(Math.Max(300, datasetJobRequest.RequestTimeoutSeconds ?? 300) + 120);

                // 2. Save each status response.
                for (int attempt = 1; ; attempt++)
                {
                    ParallelModelDatasetStatusResponseModel parallelModelDatasetStatusResponseModel;
                    try
                    {
                        parallelModelDatasetStatusResponseModel = await parallelModelClient.DatasetClient.StatusAsync(
                            modelId: modelId,
                            jobId: jobId,
                            computeSize: computeSize,
                            timeout: apiTimeout,
                            cancellationToken: cancellationToken);
                    }
                    catch (ParallelModelApiException exception)
                    {
                        SaveWorkflowApiError(NextFileName($"status-{attempt:000}-error"), exception);
                        thrownApiErrorSaved = true;
                        throw;
                    }

                    SaveWorkflowResponse(NextFileName($"status-{attempt:000}"), parallelModelDatasetStatusResponseModel);
                    if (parallelModelDatasetStatusResponseModel is ParallelModelDatasetStatusResponseModel.Error errorStatus)
                    {
                        Console.WriteLine($"Dataset '{name}' status error response: " +
                            JsonSerializer.Serialize(errorStatus, errorStatus.GetType(),
                                new JsonSerializerOptions { WriteIndented = true }));
                        Assert.Fail($"Dataset '{name}' status API error: " +
                            $"HTTP {errorStatus.StatusCode}, {errorStatus.ErrorCode}: {errorStatus.Detail}");
                    }
                    ParallelModelDatasetStatusResponseModel.Success status = Assert
                        .IsType<ParallelModelDatasetStatusResponseModel.Success>(parallelModelDatasetStatusResponseModel);
                    Assert.Equal(jobId, status.JobId);
                    if (string.Equals(status.Status, "success", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(status.Status, "succeeded", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(status.Status, "completed", StringComparison.OrdinalIgnoreCase))
                        break;
                    if (string.Equals(status.Status, "error", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(status.Status, "failed", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(status.Status, "cancelled", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(status.Status, "deadletter", StringComparison.OrdinalIgnoreCase))
                    {
                        Assert.Fail($"Dataset '{name}' job {jobId} ended with status '{status.Status}'.");
                    }
                    await WaitForNextWorkflowPollAsync(statusDeadline, pollingInterval,
                        $"status=success for job {jobId}", cancellationToken);
                }

                // 3. Save each raw log response
                const int maxLogPollAttempts = 5;
                TimeSpan logPollingInterval = TimeSpan.FromMinutes(1);
                bool logsFound = false;
                for (int attempt = 1; attempt <= maxLogPollAttempts; attempt++)
                {
                    try
                    {
                        IReadOnlyList<ParallelModelDatasetLogResponseModel> logResponse =
                            await parallelModelClient.DatasetClient.LogAsync(
                                modelId: modelId,
                                jobId: jobId,
                                computeSize: computeSize,
                                timeout: apiTimeout,
                                cancellationToken: cancellationToken);
                        JsonElement rawLogResponse = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(logResponse));
                        SaveWorkflowJson(NextFileName($"log-{attempt:000}"), rawLogResponse);
                        PrintWorkflowErrorPayloadIfPresent($"{testName}-log-{attempt:000}", rawLogResponse);
                        if (HasWorkflowLogs(rawLogResponse))
                        {
                            logsFound = true;
                            break;
                        }
                        Console.WriteLine($"Dataset '{name}' job {jobId}: log response " +
                            $"{attempt}/{maxLogPollAttempts} contains no recognised log entries.");
                    }
                    catch (ParallelModelApiException exception)
                    {
                        SaveWorkflowApiError(NextFileName($"log-{attempt:000}-error"), exception);
                        if ((int)exception.StatusCode != 404)
                        {
                            thrownApiErrorSaved = true;
                            throw;
                        }
                    }

                    if (attempt < maxLogPollAttempts)
                        await Task.Delay(logPollingInterval, cancellationToken);
                }

                if (!logsFound)
                    Console.WriteLine($"Dataset '{name}' job {jobId}: no log entries detected " +
                        $"after {maxLogPollAttempts} attempts; checking the job result anyway.");

                // 4. Save the result as the raw JSON object; no extraction.
                ParallelModelDatasetResultResponseModel parallelModelDatasetResultResponseModel;
                DateTimeOffset resultDeadline = DateTimeOffset.UtcNow.AddMinutes(5);
                for (int attempt = 1; ; attempt++)
                {
                    try
                    {
                        parallelModelDatasetResultResponseModel = await parallelModelClient.DatasetClient.ResultAsync(
                                modelId: modelId,
                                jobId: jobId,
                                computeSize: computeSize,
                                inputEncryptionKey: encryptionKey,
                                timeout: apiTimeout,
                                cancellationToken: cancellationToken);
                        JsonElement rawResultResponse = JsonSerializer.Deserialize<JsonElement>(JsonSerializer.Serialize(parallelModelDatasetResultResponseModel));
                        SaveWorkflowJson(NextFileName("result"), rawResultResponse);
                        PrintWorkflowErrorPayloadIfPresent($"{testName}-result", rawResultResponse);
                        break;
                    }
                    catch (ParallelModelApiException exception)
                    {
                        SaveWorkflowApiError(NextFileName($"result-{attempt:000}-error"), exception);
                        int statusCode = (int)exception.StatusCode;
                        if (statusCode is not (404 or 408 or 409 or 429 or >= 500))
                        {
                            thrownApiErrorSaved = true;
                            throw;
                        }
                        await WaitForNextWorkflowPollAsync(resultDeadline, pollingInterval,
                            $"a result for job {jobId}", cancellationToken);
                    }
                }

                // 5. Extract ALL artifacts listed in the result.
                IReadOnlyList<string> artifactFiles = parallelModelDatasetResultResponseModel.ArtifactFiles
                    ?? throw new JsonException($"Dataset '{name}' result has no artifact_files list.");
                if (artifactFiles.Count == 0)
                    throw new JsonException($"Dataset '{name}' result contains an empty artifact_files list.");
                List<string> failedArtifacts = new();
                List<(int ArtifactIndex, string FilePath, Guid BlobId)> extractedArtifacts = new();
                for (int index = 0; index < artifactFiles.Count; index++)
                {
                    string? filePath = artifactFiles[index];
                    string stage = $"extract-{index + 1:000}";
                    if (string.IsNullOrWhiteSpace(filePath))
                    {
                        JsonException exception = new($"artifact_files[{index}] is empty.");
                        SaveWorkflowException(NextFileName($"{stage}-error"), exception);
                        failedArtifacts.Add($"artifact_files[{index}] (empty path)");
                        continue;
                    }
                    const int maxExtractAttempts = 5;
                    for (int attempt = 1; attempt <= maxExtractAttempts; attempt++)
                    {
                        try
                        {
                            ParallelModelDatasetExtractResponseModel parallelModelDatasetExtractResponseModelextractResponse =
                                await parallelModelClient.DatasetClient.ExtractAsync(
                                    modelId: modelId,
                                    jobId: jobId,
                                    filePath: filePath,
                                    computeSize: computeSize,
                                    inputEncryptionKey: encryptionKey,
                                    outputEncryptionKey: encryptionKey,
                                    timeout: apiTimeout,
                                    cancellationToken: cancellationToken);
                            JsonElement rawExtractResponse = JsonSerializer
                                .Deserialize<JsonElement>(JsonSerializer.Serialize(parallelModelDatasetExtractResponseModelextractResponse));
                            SaveWorkflowJson(NextFileName(stage), rawExtractResponse);
                            PrintWorkflowErrorPayloadIfPresent($"{testName}-{stage}", rawExtractResponse);
                            extractedArtifacts.Add((index + 1, filePath, parallelModelDatasetExtractResponseModelextractResponse.UploadedBlobId));
                            Console.WriteLine($"Dataset '{name}' extracted artifact: {filePath} (blob {parallelModelDatasetExtractResponseModelextractResponse.UploadedBlobId})");
                            break;
                        }
                        catch (ParallelModelApiException exception)
                        {
                            int statusCode = (int)exception.StatusCode;
                            bool canRetry = attempt < maxExtractAttempts &&
                                (statusCode is 404 or 408 or 409 or 429 or >= 500);
                            SaveWorkflowApiError(
                                NextFileName(canRetry ? $"{stage}-attempt-{attempt:000}-error" : $"{stage}-error"),
                                exception);
                            if (!canRetry)
                            {
                                failedArtifacts.Add(filePath);
                                break;
                            }
                        }
                        catch (Exception exception) when (exception is not OperationCanceledException)
                        {
                            SaveWorkflowException(NextFileName($"{stage}-error"), exception);
                            failedArtifacts.Add(filePath);
                            break;
                        }
                        await Task.Delay(pollingInterval, cancellationToken);
                    }
                }
                Assert.True(failedArtifacts.Count == 0,
                    $"Dataset '{name}' job {jobId}: failed to extract " +
                    $"{failedArtifacts.Count}/{artifactFiles.Count} artifacts: " +
                    string.Join(", ", failedArtifacts));
                Assert.Equal(artifactFiles.Count, extractedArtifacts.Count);

                // 6. Download every blob created by the extract stage, in artifact order.
                List<string> failedDownloads = new();
                string outputDirectory = TestResponseWriterHelper.GetOutputDirectory(TestResponseWriterHelper.Dataset);
                Directory.CreateDirectory(outputDirectory);
                foreach ((int artifactIndex, string filePath, Guid blobId) in extractedArtifacts)
                {
                    string stage = $"download-{artifactIndex:000}";
                    const int maxDownloadAttempts = 5;
                    for (int attempt = 1; attempt <= maxDownloadAttempts; attempt++)
                    {
                        try
                        {
                            byte[] downloadedBytes = await parallelModelClient.DatasetClient.DownloadBytesAsync(
                                modelId: modelId,
                                jobId: jobId,
                                datasetBlobId: blobId,
                                computeSize: computeSize,
                                inputEncryptionKey: encryptionKey,
                                timeout: apiTimeout,
                                cancellationToken: cancellationToken);
                            Assert.NotEmpty(downloadedBytes);
                            string originalName = Path.GetFileName(filePath.Replace('\\', '/')) ?? string.Empty;
                            if (string.IsNullOrWhiteSpace(originalName))
                                originalName = $"{blobId:N}.bin";
                            char[] invalidChars = Path.GetInvalidFileNameChars();
                            string safeName = new string(originalName.Select(character =>
                                invalidChars.Contains(character) || "<>:\"/\\|?*".Contains(character)
                                    ? '_' : character).ToArray());
                            string outputName = NextFileName($"{stage}-{safeName}");
                            string outputPath = Path.Combine(outputDirectory, outputName);
                            await File.WriteAllBytesAsync(outputPath, downloadedBytes, cancellationToken);
                            Assert.Equal(downloadedBytes,
                                await File.ReadAllBytesAsync(outputPath, cancellationToken));
                            SaveWorkflowJson(NextFileName($"{stage}-file-info"),
                                JsonSerializer.SerializeToElement(new
                                {
                                    artifact_path = filePath,
                                    uploaded_blob_id = blobId,
                                    downloaded_file = Path.GetFileName(outputPath),
                                    size_bytes = downloadedBytes.Length
                                }));
                            Console.WriteLine($"Dataset '{name}' downloaded {filePath} " +
                                $"(blob {blobId}, {downloadedBytes.Length} bytes) to {outputPath}");
                            break;
                        }
                        catch (ParallelModelApiException exception)
                        {
                            int statusCode = (int)exception.StatusCode;
                            bool canRetry = attempt < maxDownloadAttempts &&
                                (statusCode is 404 or 408 or 409 or 429 or >= 500);
                            SaveWorkflowApiError(
                                NextFileName(canRetry ? $"{stage}-attempt-{attempt:000}-error" : $"{stage}-error"),
                                exception);
                            if (!canRetry)
                            {
                                failedDownloads.Add($"{filePath} (blob {blobId})");
                                break;
                            }
                        }
                        catch (Exception exception) when (exception is not OperationCanceledException)
                        {
                            SaveWorkflowException(NextFileName($"{stage}-error"), exception);
                            failedDownloads.Add($"{filePath} (blob {blobId})");
                            break;
                        }
                        await Task.Delay(pollingInterval, cancellationToken);
                    }
                }
                Assert.True(failedDownloads.Count == 0,
                    $"Dataset '{name}' job {jobId}: failed to download " +
                    $"{failedDownloads.Count}/{extractedArtifacts.Count} extracted artifacts: " +
                    string.Join(", ", failedDownloads));
            }
            catch (ParallelModelApiException exception)
            {
                if (!thrownApiErrorSaved)
                    SaveWorkflowApiError(NextFileName("error"), exception);
                throw;
            }
            catch (Exception exception)
            {
                SaveWorkflowException(NextFileName("error"), exception);
                throw;
            }
        }

        public static TheoryData<string, ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>> DatasetRequests => new()
        {
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.Fetch20Newsgroups,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.Fetch20Newsgroups,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            Subset = "train",
                            Remove = new List<string> { "headers", "footers", "quotes" },
                            NRetries = 1,
                            Delay = 1.0
                        },
                        AllowNetwork = true
                    },
                    RequestTimeoutSeconds = 1800,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-fetch_20newsgroups.zip",
                        Description = "scikit-learn datasets operation: fetch_20newsgroups",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "fetch_20newsgroups" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.Fetch20NewsgroupsVectorized,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.Fetch20NewsgroupsVectorized,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            Subset = "train",
                            Normalize = true,
                            NRetries = 1,
                            Delay = 1.0
                        },
                        AllowNetwork = true
                    },
                    RequestTimeoutSeconds = 1800,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-fetch_20newsgroups_vectorized.zip",
                        Description = "scikit-learn datasets operation: fetch_20newsgroups_vectorized",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "fetch_20newsgroups_vectorized" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.FetchCaliforniaHousing,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.FetchCaliforniaHousing,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NRetries = 1,
                            Delay = 1.0
                        },
                        AllowNetwork = true
                    },
                    RequestTimeoutSeconds = 1800,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-fetch_california_housing.zip",
                        Description = "scikit-learn datasets operation: fetch_california_housing",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "fetch_california_housing" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.FetchOpenml,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.FetchOpenml,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            DataId = 61,
                            NRetries = 1,
                            Delay = 1.0
                        },
                        AllowNetwork = true
                    },
                    RequestTimeoutSeconds = 1800,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-fetch_openml.zip",
                        Description = "scikit-learn datasets operation: fetch_openml",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "fetch_openml" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.LoadBreastCancer,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadBreastCancer,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams()
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-load_breast_cancer.zip",
                        Description = "scikit-learn datasets operation: load_breast_cancer",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "load_breast_cancer" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.LoadDiabetes,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadDiabetes,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            Scaled = true
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-load_diabetes.zip",
                        Description = "scikit-learn datasets operation: load_diabetes",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "load_diabetes" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.LoadIris,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadIris,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams()
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-load_iris.zip",
                        Description = "scikit-learn datasets operation: load_iris",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "load_iris" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.LoadLinnerud,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadLinnerud,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams()
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-load_linnerud.zip",
                        Description = "scikit-learn datasets operation: load_linnerud",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "load_linnerud" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.LoadWine,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadWine,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams()
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-load_wine.zip",
                        Description = "scikit-learn datasets operation: load_wine",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "load_wine" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeBiclusters,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeBiclusters,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            Shape = new List<int> { 80, 24 },
                            NClusters = JsonSerializer.SerializeToElement(4),
                            Noise = 0.15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_biclusters.zip",
                        Description = "scikit-learn datasets operation: make_biclusters",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_biclusters" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeBlobs,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeBlobs,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 3,
                            Centers = 4,
                            ClusterStd = 1.2,
                            ReturnCenters = true,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_blobs.zip",
                        Description = "scikit-learn datasets operation: make_blobs",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_blobs" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeCheckerboard,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeCheckerboard,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            Shape = new List<int> { 90, 30 },
                            NClusters = JsonSerializer.SerializeToElement(new[] { 3, 4 }),
                            Noise = 0.15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_checkerboard.zip",
                        Description = "scikit-learn datasets operation: make_checkerboard",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_checkerboard" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeCircles,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeCircles,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.05,
                            Factor = 0.5,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_circles.zip",
                        Description = "scikit-learn datasets operation: make_circles",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_circles" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeClassification,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeClassification,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 12,
                            NInformative = 7,
                            NRedundant = 2,
                            NRepeated = 0,
                            NClasses = 3,
                            NClustersPerClass = 1,
                            FlipY = 0.01,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_classification.zip",
                        Description = "scikit-learn datasets operation: make_classification",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_classification" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman1,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman1,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 10,
                            Noise = 0.15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_friedman1.zip",
                        Description = "scikit-learn datasets operation: make_friedman1",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_friedman1" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman2,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman2,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_friedman2.zip",
                        Description = "scikit-learn datasets operation: make_friedman2",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_friedman2" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman3,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman3,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_friedman3.zip",
                        Description = "scikit-learn datasets operation: make_friedman3",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_friedman3" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeGaussianQuantiles,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeGaussianQuantiles,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 3,
                            NClasses = 3,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_gaussian_quantiles.zip",
                        Description = "scikit-learn datasets operation: make_gaussian_quantiles",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_gaussian_quantiles" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeHastie102,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeHastie102,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_hastie_10_2.zip",
                        Description = "scikit-learn datasets operation: make_hastie_10_2",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_hastie_10_2" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeLowRankMatrix,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeLowRankMatrix,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 180,
                            NFeatures = 12,
                            EffectiveRank = 5,
                            TailStrength = 0.1,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_low_rank_matrix.zip",
                        Description = "scikit-learn datasets operation: make_low_rank_matrix",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_low_rank_matrix" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeMoons,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeMoons,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.08,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_moons.zip",
                        Description = "scikit-learn datasets operation: make_moons",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_moons" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeMultilabelClassification,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeMultilabelClassification,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 15,
                            NClasses = 4,
                            NLabels = 2,
                            AllowUnlabeled = false,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_multilabel_classification.zip",
                        Description = "scikit-learn datasets operation: make_multilabel_classification",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_multilabel_classification" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeRegression,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeRegression,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 10,
                            NInformative = 6,
                            NTargets = 1,
                            Noise = 4.0,
                            Coef = true,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_regression.zip",
                        Description = "scikit-learn datasets operation: make_regression",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_regression" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSCurve,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSCurve,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.05,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_s_curve.zip",
                        Description = "scikit-learn datasets operation: make_s_curve",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_s_curve" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseCodedSignal,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseCodedSignal,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 120,
                            NFeatures = 15,
                            NComponents = 25,
                            NNonzeroCoefs = 4,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_sparse_coded_signal.zip",
                        Description = "scikit-learn datasets operation: make_sparse_coded_signal",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_sparse_coded_signal" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseSpdMatrix,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseSpdMatrix,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NDim = 30,
                            Alpha = 0.95,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_sparse_spd_matrix.zip",
                        Description = "scikit-learn datasets operation: make_sparse_spd_matrix",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_sparse_spd_matrix" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseUncorrelated,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseUncorrelated,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 10,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_sparse_uncorrelated.zip",
                        Description = "scikit-learn datasets operation: make_sparse_uncorrelated",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_sparse_uncorrelated" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSpdMatrix,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSpdMatrix,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NDim = 15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_spd_matrix.zip",
                        Description = "scikit-learn datasets operation: make_spd_matrix",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_spd_matrix" }
                    }
                }
            },
            {
                DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSwissRoll,
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSwissRoll,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.05,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_swiss_roll.zip",
                        Description = "scikit-learn datasets operation: make_swiss_roll",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_swiss_roll" }
                    }
                }
            }
        };

        private static async Task WaitForNextWorkflowPollAsync(
            DateTimeOffset deadline,
            TimeSpan interval,
            string waitingFor,
            CancellationToken cancellationToken)
        {
            TimeSpan remaining = deadline - DateTimeOffset.UtcNow;
            if (remaining <= TimeSpan.Zero)
                throw new TimeoutException($"Timed out waiting for {waitingFor}.");
            await Task.Delay(remaining < interval ? remaining : interval, cancellationToken);
        }

        private static bool HasWorkflowLogs(JsonElement value, int depth = 0)
        {
            if (depth > 8)
                return false;
            if (value.ValueKind == JsonValueKind.Array)
                return value.GetArrayLength() > 0;
            if (value.ValueKind != JsonValueKind.Object)
                return false;
            foreach (JsonProperty property in value.EnumerateObject())
            {
                if (property.Name.Equals("logs", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("entries", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("records", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("items", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("results", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("data", StringComparison.OrdinalIgnoreCase) ||
                    property.Name.Equals("response", StringComparison.OrdinalIgnoreCase))
                {
                    if (HasWorkflowLogs(property.Value, depth + 1))
                        return true;
                }
            }
            foreach (JsonProperty property in value.EnumerateObject())
            {
                if (property.Name.Equals("log", StringComparison.OrdinalIgnoreCase) &&
                    property.Value.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(property.Value.GetString()))
                    return true;
            }
            return false;
        }

        private static void PrintWorkflowErrorPayloadIfPresent(string name, JsonElement response)
        {
            if (response.ValueKind != JsonValueKind.Object)
                return;
            bool isError = false;
            foreach (JsonProperty property in response.EnumerateObject())
            {
                if (property.Name.Equals("error", StringComparison.OrdinalIgnoreCase) &&
                    property.Value.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
                    isError = true;
                else if (property.Name.Equals("ok", StringComparison.OrdinalIgnoreCase) &&
                         property.Value.ValueKind == JsonValueKind.False)
                    isError = true;
                else if (property.Name.Equals("status", StringComparison.OrdinalIgnoreCase) &&
                         property.Value.ValueKind == JsonValueKind.String &&
                         (string.Equals(property.Value.GetString(), "error", StringComparison.OrdinalIgnoreCase) ||
                          string.Equals(property.Value.GetString(), "failed", StringComparison.OrdinalIgnoreCase)))
                    isError = true;
            }
            if (isError)
                Console.WriteLine($"API error response ({name}): " +
                    JsonSerializer.Serialize(response, new JsonSerializerOptions { WriteIndented = true }));
        }

        private static void SaveWorkflowResponse<TResponse>(string name, TResponse response)
            where TResponse : class
        {
            ArgumentNullException.ThrowIfNull(response);
            TestResponseWriterHelper.Save(
                TestResponseWriterHelper.Dataset,
                name,
                JsonSerializer.SerializeToElement(response, response.GetType()));
        }

        private static void SaveWorkflowJson(string name, JsonElement response) =>
            TestResponseWriterHelper.Save(TestResponseWriterHelper.Dataset, name, response);

        private static void SaveWorkflowApiError(string name, ParallelModelApiException exception)
        {
            var error = new
            {
                error_type = exception.GetType().FullName,
                message = exception.Message,
                status_code = (int)exception.StatusCode,
                error_code = exception.ErrorCode,
                detail = exception.Detail,
                trace_id = exception.TraceId,
                request_id = exception.RequestId,
                validation_errors = exception.ValidationErrors,
                retry_after = exception.RetryAfter
            };
            Console.WriteLine($"API error ({name}): " +
                JsonSerializer.Serialize(error, new JsonSerializerOptions { WriteIndented = true }));
            TestResponseWriterHelper.Save(TestResponseWriterHelper.Dataset, name, error);
        }
        private static void SaveWorkflowException(string name, Exception exception)
        {
            var error = new
            {
                error_type = exception.GetType().FullName,
                message = exception.Message,
                stack_trace = exception.StackTrace,
                inner_exception = exception.InnerException is null ? null : new
                {
                    error_type = exception.InnerException.GetType().FullName,
                    message = exception.InnerException.Message
                }
            };
            Console.WriteLine($"Test error ({name}): " +
                JsonSerializer.Serialize(error, new JsonSerializerOptions { WriteIndented = true }));
            TestResponseWriterHelper.Save(TestResponseWriterHelper.Dataset, name, error);
        }

        private static async Task WaitForSendSlotAsync(CancellationToken cancellationToken)
        {
            await semaphoreSlim.WaitAsync(cancellationToken);
            try
            {
                TimeSpan remaining = _lastSendStartedAt + MinimumSendInterval - DateTimeOffset.UtcNow;
                if (remaining > TimeSpan.Zero)
                    await Task.Delay(remaining, cancellationToken);
                _lastSendStartedAt = DateTimeOffset.UtcNow;
            }
            finally
            {
                semaphoreSlim.Release();
            }
        }

        private static void SaveRequest(string name, ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams> datasetJobRequest)
        {
            string directory = TestResponseWriterHelper.GetOutputDirectory(TestResponseWriterHelper.Dataset);
            Directory.CreateDirectory(directory);
            string target = Path.Combine(directory, $"{name}-request.json");
            string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                string json = JsonSerializer.Serialize(datasetJobRequest, new JsonSerializerOptions
                {
                    WriteIndented = true
                });
                File.WriteAllText(temporary, json);
                File.Move(temporary, target, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        private static void SaveResponse<TResponse>(string name, TResponse response)
            where TResponse : class
        {
            ArgumentNullException.ThrowIfNull(response);
            JsonElement data = response switch
            {
                ParallelModelDatasetStatusResponseModel.Success success =>
                    JsonSerializer.SerializeToElement(success),
                ParallelModelDatasetStatusResponseModel.Error error =>
                    JsonSerializer.SerializeToElement(error),
                ParallelModelDatasetCancelResponseModel.Success success =>
                    JsonSerializer.SerializeToElement(success),
                ParallelModelDatasetCancelResponseModel.Error error =>
                    JsonSerializer.SerializeToElement(error),
                _ => JsonSerializer.SerializeToElement(response, response.GetType())
            };
            if (response is ParallelModelDatasetStatusResponseModel.Success
                or ParallelModelDatasetCancelResponseModel.Success)
            {
                if (!data.TryGetProperty("job_id", out _) ||
                    !data.TryGetProperty("status", out _))
                {
                    throw new JsonException(
                        $"{response.GetType().Name} serialized without job_id/status.");
                }
            }
            TestResponseWriterHelper.Save(
                TestResponseWriterHelper.Dataset,
                name,
                new
                {
                    data
                },
                source: "live-api");
        }

        private static void SaveError(string name, Exception exception) =>
            TestResponseWriterHelper.Save(TestResponseWriterHelper.Dataset, name + "-error", new
            {
                error_type = exception.GetType().FullName,
                note = "See test runner for details; exception messages may contain secrets and are not saved."
            }, source: "live-api");
    }
}
