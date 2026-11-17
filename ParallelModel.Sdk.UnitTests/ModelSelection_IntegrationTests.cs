using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.ML.ModelSelection.Models;
using ParallelModel.Sdk.ML.ModelSelection.Models.Requests;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests;

/// <summary>
/// Live end-to-end ModelSelection test:
/// dataset/send -> dataset/status -> dataset/log -> dataset/result -> dataset/extract
/// -> dataset/download -> model-selection/send -> status -> log -> result -> extract.
/// Requires a live ParallelModel environment. Dataset generation is cached per profile.
/// </summary>
public sealed class ModelSelection_IntegrationTests
{
    private const string OutputCategory = TestResponseWriterHelper.ModelSelection;
    private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(300);
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan MinimumSendInterval = TimeSpan.FromSeconds(12);
    private static readonly SemaphoreSlim SendGate = new(1, 1);
    private static DateTimeOffset _lastSent = DateTimeOffset.MinValue;
    private static readonly SemaphoreSlim ExtractGate = new(1, 1);
    private static readonly ConcurrentDictionary<string, Lazy<Task<DatasetFixture>>> DatasetCache = new();

    private sealed record DatasetFixture(
        Guid JobId, Guid BlobId, string FileFormat,
        IReadOnlyList<string> FeatureColumns, string TargetColumn,
        string SourcePath);

    public static TheoryData<string, string> ModelSelectionRequests => new()
    {
        { "CheckCv", "classification" },
        { "CrossValPredict", "classification" },
        { "CrossValScore", "classification" },
        { "CrossValidate", "classification" },
        { "FixedThresholdClassifier", "classification" },
        { "GridSearchCV", "classification" },
        { "HalvingGridSearchCV", "classification" },
        { "HalvingRandomSearchCV", "classification" },
        { "KFold", "classification" },
        { "LearningCurveDisplay", "classification" },
        { "LearningCurve", "classification" },
        { "LeaveOneOut", "small-classification" },
        { "LeavePOut", "small-classification" },
        { "ParameterGrid", "classification" },
        { "ParameterSampler", "classification" },
        { "PermutationTestScore", "classification" },
        { "RandomizedSearchCV", "classification" },
        { "RepeatedKFold", "classification" },
        { "RepeatedStratifiedKFold", "classification" },
        { "ShuffleSplit", "classification" },
        { "StratifiedKFold", "classification" },
        { "StratifiedShuffleSplit", "classification" },
        { "TimeSeriesSplit", "regression" },
        { "TrainTestSplit", "classification" },
        { "TunedThresholdClassifierCV", "classification" },
        { "ValidationCurveDisplay", "classification" },
        { "ValidationCurve", "classification" },
    };

    [Theory]
    [MemberData(nameof(ModelSelectionRequests))]
    public async Task DatasetThenModelSelectionWorkflow(string name, string datasetProfile)
    {
        TestEnvironmentHelper.LoadEnvIfAvailable();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modelId = TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
        string computeSize = TestEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
        string encryptionKey = TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");
        DefaultParallelModelAuthenticationOptions defaultParallelModelAuthenticationOptions = new DefaultParallelModelAuthenticationOptions
        {
            Region = TestEnvironmentHelper.Required("PARALLELMODEL_REGION"),
            ClientId = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
            ClientSecret = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
            Timeout = TimeSpan.FromSeconds(90),
            AutoRefreshToken = true,
            RefreshBeforeExpiry = TimeSpan.FromMinutes(2),
            RetryOnUnauthorized = true,
            MaxRetries = 3
        };
        ParallelModelClient client = new ParallelModelClient(defaultParallelModelAuthenticationOptions);
        string prefix = $"ModelSelection-{name}";
        int fileNumber = 0;
        string Next(string step) => $"{prefix}-{++fileNumber:000}-{step}";

        try
        {
            // create dataset
            Lazy<Task<DatasetFixture>> lazyDatasetFixture = DatasetCache.GetOrAdd(datasetProfile,
                key => new Lazy<Task<DatasetFixture>>(() => GenerateDatasetAsync(
                    key, client, modelId, computeSize, encryptionKey, cancellationToken),
                    LazyThreadSafetyMode.ExecutionAndPublication));
            DatasetFixture datasetFixture = await lazyDatasetFixture.Value;
            Assert.NotEqual(Guid.Empty, datasetFixture.BlobId);
            Save(Next("dataset-handoff"), new
            {
                dataset_job_id = datasetFixture.JobId,
                input_blob_id = datasetFixture.BlobId,
                file_format = datasetFixture.FileFormat,
                feature_columns = datasetFixture.FeatureColumns,
                target_column = datasetFixture.TargetColumn,
                source_artifact_path = datasetFixture.SourcePath
            });

            //model-selection/send
            await WaitForSendSlotAsync(cancellationToken);
            ParallelModelModelSelectionSendResponseModel parallelModelModelSelectionSendResponseModel = await SendSelectionAsync(
                name, client, modelId, datasetFixture, computeSize, encryptionKey,
                cancellationToken, Next("request"));
            Save(Next("send-response"), parallelModelModelSelectionSendResponseModel);
            Assert.Equal("published", parallelModelModelSelectionSendResponseModel.Status);
            Assert.NotEqual(Guid.Empty, parallelModelModelSelectionSendResponseModel.JobId);

            //model-selection/status
            Guid jobId = parallelModelModelSelectionSendResponseModel.JobId;
            await PollSelectionStatusAsync(client, modelId, jobId, computeSize, Next, cancellationToken);

            //model-selection/log
            await CollectSelectionLogsAsync(client, modelId, jobId, computeSize, Next, cancellationToken);

            //model-selection/result
            ParallelModelModelSelectionResultResponseModel parallelModelModelSelectionResultResponseModel = await PollSelectionResultAsync(client, modelId, jobId,
                computeSize, encryptionKey, Next, cancellationToken);

            List<string> artifacts = parallelModelModelSelectionResultResponseModel.ArtifactFiles;
            int extracted = 0;
            foreach (string fileName in artifacts.Distinct(StringComparer.Ordinal))
            {
                // model-selection/extract
                ParallelModelModelSelectionExtractResponseModel parallelModelModelSelectionExtractResponseModel =
                    await ExtractSelectionAsync(client, modelId, jobId, fileName, computeSize, encryptionKey, Next, cancellationToken);
                Assert.NotEqual(Guid.Empty, parallelModelModelSelectionExtractResponseModel.UploadedBlobId);
                extracted++;
                Save(Next("extraction-handoff"), new
                {
                    artifact_path = fileName,
                    source_blob_id = parallelModelModelSelectionExtractResponseModel.SourceBlobId,
                    uploaded_blob_id = parallelModelModelSelectionExtractResponseModel.UploadedBlobId
                });
                // model-selection/download
                await DownloadAndSaveSelectionArtifactAsync(
                    client: client,
                    modelId: modelId,
                    jobId: jobId,
                    blobId: parallelModelModelSelectionExtractResponseModel.UploadedBlobId,
                    artifactPath: fileName,
                    computeSize: computeSize,
                    encryptionKey: encryptionKey,
                    next: Next,
                    cancellationToken: cancellationToken);
            }
            Assert.Equal(artifacts.Distinct(StringComparer.Ordinal).Count(), extracted);



        }
        catch (ParallelModelApiException ex)
        {
            SaveApiError(Next("error"), ex);
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            TestResponseWriterHelper.SaveException(OutputCategory, Next("error"), ex, source: "live-api");
            throw;
        }
    }


    private static Task<DatasetFixture> GetDatasetAsync(
        string profile, ParallelModelClient client, Guid modelId,
        string computeSize, string encryptionKey, CancellationToken token)
    {
        Lazy<Task<DatasetFixture>> lazy = DatasetCache.GetOrAdd(profile,
            key => new Lazy<Task<DatasetFixture>>(() => GenerateDatasetAsync(
                key, client, modelId, computeSize, encryptionKey, token),
                LazyThreadSafetyMode.ExecutionAndPublication));
        return lazy.Value;
    }

    private static ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
        CreateDatasetRequest(string profile)
    {
        bool regression = profile == "regression";
        bool small = profile == "small-classification";
        if (!regression && profile is not ("classification" or "small-classification"))
            throw new ArgumentOutOfRangeException(nameof(profile), profile, "Unknown dataset profile.");
        string algorithm = regression
            ? DatasetPredefinedValues.DatasetAlgorithmTypes.MakeRegression
            : DatasetPredefinedValues.DatasetAlgorithmTypes.MakeClassification;

        ScikitLearnDatasetAlgorithmParams parameters = regression
            ? new ScikitLearnDatasetAlgorithmParams
            {
                NSamples = 180,
                NFeatures = 8,
                NInformative = 6,
                NTargets = 1,
                Noise = 1.0,
                RandomState = 42
            }
            : new ScikitLearnDatasetAlgorithmParams
            {
                NSamples = small ? 16 : 180,
                NFeatures = small ? 5 : 8,
                NInformative = small ? 3 : 5,
                NRedundant = 0,
                NRepeated = 0,
                NClasses = 2,
                NClustersPerClass = 1,
                FlipY = 0.0,
                RandomState = 42
            };

        return new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
        {
            Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
            {
                AlgorithmType = algorithm,
                PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                AlgorithmParams = parameters
            },
            RequestTimeoutSeconds = 300,
            Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
            {
                Name = $"model-selection-{profile}.zip",
                Description = $"Generated for ML/ModelSelection integration tests: {profile}",
                RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                Tags = new List<string> { "model-selection", "integration-tests", profile }
            }
        };
    }

    private static async Task<DatasetFixture> GenerateDatasetAsync(
        string profile, ParallelModelClient client, Guid modelId,
        string computeSize, string encryptionKey, CancellationToken token)
    {
        string prefix = $"Dataset-for-ModelSelection-{profile}";
        int serial = 0;
        string Next(string step) => $"{prefix}-{++serial:000}-{step}";
        try
        {
            ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams> request =
                CreateDatasetRequest(profile);
            Save(Next("request"), request);
            await WaitForSendSlotAsync(token);
            ParallelModelDatasetSendResponseModel<ScikitLearnDatasetAlgorithmParams> sent =
                await client.DatasetClient.SendAsync(
                    modelId, request, computeSize, encryptionKey, ApiTimeout, token);
            Save(Next("send-response"), sent);
            Assert.Equal("published", sent.Status);
            Assert.NotEqual(Guid.Empty, sent.JobId);

            await PollDatasetStatusAsync(client, modelId, sent.JobId, computeSize, Next, token);
            await CollectDatasetLogsAsync(client, modelId, sent.JobId, computeSize, Next, token);
            ParallelModelDatasetResultResponseModel result = await PollDatasetResultAsync(
                client, modelId, sent.JobId, computeSize, encryptionKey, Next, token);

            ParallelModelDatasetResultResponseModel.StatsModel stats = result.Stats
                ?? throw new JsonException("Dataset result has no stats.");
            List<string> features = stats.FeatureColumns
                ?? throw new JsonException("Dataset result is missing stats.feature_columns.");
            List<string> targets = stats.TargetColumns
                ?? throw new JsonException("Dataset result is missing stats.target_columns.");
            if (features.Count == 0 || targets.Count != 1)
                throw new JsonException("Expected nonempty feature_columns and exactly one target_column.");

            string path = result.ArtifactFiles?.FirstOrDefault(x =>
                x.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                ?? throw new JsonException("Dataset result does not list a CSV in artifact_files.");

            ParallelModelDatasetExtractResponseModel extract = await ExtractDatasetAsync(
                client, modelId, sent.JobId, path, computeSize, encryptionKey, Next, token);
            Assert.NotEqual(Guid.Empty, extract.UploadedBlobId);

            // Download the actual extracted blob to make sure the handoff is valid.
            byte[] csv = await client.DatasetClient.DownloadBytesAsync(
                modelId, sent.JobId, extract.UploadedBlobId, computeSize, encryptionKey,
                ApiTimeout, token);
            Assert.NotEmpty(csv);
            Save(Next("download-manifest"), new
            {
                source_file = path,
                uploaded_blob_id = extract.UploadedBlobId,
                length_bytes = csv.Length
            });

            // The downloaded CSV is the source of truth for its available column names.
            string header = FirstCsvLine(csv);
            List<string> actualColumns = ParseCsvHeader(header);
            foreach (string required in features.Append(targets[0]))
                Assert.Contains(required, actualColumns);
            string format = "csv";
            Save(Next("dataset-fixture"), new
            {
                job_id = sent.JobId,
                input_blob_id = extract.UploadedBlobId,
                file_format = format,
                feature_columns = features,
                target_column = targets[0],
                csv_columns = actualColumns
            });
            return new DatasetFixture(sent.JobId, extract.UploadedBlobId,
                format, features.ToArray(), targets[0], path);
        }
        catch (ParallelModelApiException ex)
        {
            SaveApiError(Next("error"), ex);
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            TestResponseWriterHelper.SaveException(
                OutputCategory, Next("error"), ex, source: "live-api");
            throw;
        }
    }

    private static string FirstCsvLine(byte[] data)
    {
        string text = Encoding.UTF8.GetString(data);
        // Tolerates UTF-8 BOM; only the first header record is required.
        text = text.TrimStart('\uFEFF');
        int end = text.IndexOfAny(new[] { '\r', '\n' });
        return end < 0 ? text : text[..end];
    }

    private static List<string> ParseCsvHeader(string line)
    {
        // CSV header parser supporting doubled quotes and commas inside quoted names.
        List<string> columns = new();
        StringBuilder field = new();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else
                    quoted = !quoted;
            }
            else if (c == ',' && !quoted)
            {
                columns.Add(field.ToString());
                field.Clear();
            }
            else
                field.Append(c);
        }
        columns.Add(field.ToString());
        return columns;
    }

    private static async Task PollDatasetStatusAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string size,
        Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(9);
        for (int i = 1; ; i++)
        {
            ParallelModelDatasetStatusResponseModel response;
            try
            {
                response = await client.DatasetClient.StatusAsync(
                    modelId, jobId, size, ApiTimeout, token);
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"status-{i:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
                await NextPollAsync(deadline, $"dataset {jobId} status", token);
                continue;
            }
            Save(next($"status-{i:000}"), response);
            var status = Assert.IsType<ParallelModelDatasetStatusResponseModel.Success>(response);
            Assert.Equal(jobId, status.JobId);
            if (IsSuccess(status.Status))
                return;
            if (IsFailed(status.Status))
                Assert.Fail($"Dataset {jobId} failed with status '{status.Status}'.");
            await NextPollAsync(deadline, $"dataset {jobId} success", token);
        }
    }

    private static async Task PollSelectionStatusAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string size,
        Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(9);
        for (int i = 1; ; i++)
        {
            ParallelModelModelSelectionStatusResponseModel response;
            try
            {
                response = await client.ModelSelectionClient.StatusAsync(
                    modelId, jobId, size, ApiTimeout, token);
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"status-{i:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
                await NextPollAsync(deadline, $"model-selection {jobId} status", token);
                continue;
            }
            Save(next($"status-{i:000}"), response);
            var status = Assert.IsType<ParallelModelModelSelectionStatusResponseModel.Success>(response);
            Assert.Equal(jobId, status.JobId);
            if (IsSuccess(status.Status))
                return;
            if (IsFailed(status.Status))
                Assert.Fail($"ModelSelection {jobId} failed with status '{status.Status}'. " +
                    "See the saved status JSON for dead-letter details.");
            await NextPollAsync(deadline, $"model-selection {jobId} success", token);
        }
    }

    private static async Task CollectDatasetLogsAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string size,
        Func<string, string> next, CancellationToken token)
    {
        for (int i = 1; i <= 5; i++)
        {
            try
            {
                var logs = await client.DatasetClient.LogAsync(
                    modelId, jobId, size, ApiTimeout, token);
                Save(next($"log-{i:000}"), logs);
                if (logs.Count > 0)
                    return;
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"log-{i:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
            }
            if (i < 5)
                await Task.Delay(TimeSpan.FromSeconds(30), token);
        }
        Console.WriteLine($"Dataset {jobId}: logs unavailable, checking result anyway.");
    }

    private static async Task CollectSelectionLogsAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string size,
        Func<string, string> next, CancellationToken token)
    {
        for (int i = 1; i <= 5; i++)
        {
            try
            {
                var logs = await client.ModelSelectionClient.LogAsync(
                    modelId, jobId, size, ApiTimeout, token);
                Save(next($"log-{i:000}"), logs);
                if (logs.Count > 0)
                    return;
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"log-{i:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
            }
            if (i < 5)
                await Task.Delay(TimeSpan.FromSeconds(30), token);
        }
        Console.WriteLine($"ModelSelection {jobId}: logs unavailable, checking result anyway.");
    }

    private static async Task<ParallelModelDatasetResultResponseModel> PollDatasetResultAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string size, string key,
        Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(5);
        for (int i = 1; ; i++)
        {
            try
            {
                var result = await client.DatasetClient.ResultAsync(
                    modelId, jobId, size, key, ApiTimeout, token);
                Save(next("result"), result);
                return result;
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"result-{i:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
                await NextPollAsync(deadline, $"dataset {jobId} result", token);
            }
        }
    }

    private static async Task<ParallelModelModelSelectionResultResponseModel> PollSelectionResultAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string size, string key,
        Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(5);
        for (int i = 1; ; i++)
        {
            try
            {
                ParallelModelModelSelectionResultResponseModel parallelModelModelSelectionResultResponseModel = await client.ModelSelectionClient.ResultAsync(
                    modelId, jobId, size, key,
                    timeout: ApiTimeout, cancellationToken: token);
                Save(next("result"), parallelModelModelSelectionResultResponseModel);
                return parallelModelModelSelectionResultResponseModel;
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"result-{i:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
                await NextPollAsync(deadline, $"model-selection {jobId} result", token);
            }
        }
    }

    private static async Task<ParallelModelDatasetExtractResponseModel> ExtractDatasetAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string path,
        string size, string key, Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(5);
        for (int i = 1; ; i++)
        {
            try
            {
                ParallelModelDatasetExtractResponseModel parallelModelDatasetExtractResponseModel = await client.DatasetClient.ExtractAsync(
                    modelId, jobId, path, size, key, key, ApiTimeout, token);
                Save(next("extract"), parallelModelDatasetExtractResponseModel);
                return parallelModelDatasetExtractResponseModel;
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"extract-{i:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
                await NextPollAsync(deadline, $"dataset {jobId} extract {path}", token);
            }
        }
    }

    private static async Task<ParallelModelModelSelectionExtractResponseModel> ExtractSelectionAsync(
        ParallelModelClient client,
        Guid modelId,
        Guid jobId,
        string path,
        string size,
        string key,
        Func<string, string> next,
        CancellationToken token)
    {
        const int maxAttempts = 6;
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(5);
        await ExtractGate.WaitAsync(token);
        try
        {
            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                TimeSpan remaining = deadline - DateTimeOffset.UtcNow;
                if (remaining <= TimeSpan.Zero)
                    throw new TimeoutException(
                        $"ModelSelection artifact extraction timed out: {path}");
                try
                {
                    TimeSpan requestTimeout = TimeSpan.FromSeconds(
                        Math.Min(90, remaining.TotalSeconds));
                    ParallelModelModelSelectionExtractResponseModel response =
                        await client.ModelSelectionClient.ExtractAsync(
                            modelId: modelId,
                            jobId: jobId,
                            fileName: path,
                            computeSize: size,
                            inputEncryptionKey: key,
                            outputEncryptionKey: key,
                            timeout: requestTimeout,
                            cancellationToken: token);
                    Save(next("extract"), response);
                    Assert.NotEqual(Guid.Empty, response.UploadedBlobId);
                    return response;
                }
                catch (ParallelModelApiException ex)
                {
                    SaveApiError(next($"extract-{attempt:000}-error"), ex);
                    if (!IsTransient(ex) || attempt == maxAttempts)
                        throw;
                    double delaySeconds = Math.Min(
                        60,
                        5 * Math.Pow(2, attempt - 1));
                    TimeSpan delay = TimeSpan.FromSeconds(delaySeconds)
                        + TimeSpan.FromMilliseconds(
                            Random.Shared.Next(0, 1500));
                    TimeSpan timeLeft = deadline - DateTimeOffset.UtcNow;
                    if (timeLeft <= TimeSpan.Zero)
                        throw new TimeoutException(
                            $"ModelSelection artifact extraction timed out: {path}", ex);
                    if (delay > timeLeft)
                        delay = timeLeft;
                    Console.WriteLine(
                        $"ModelSelection extraction failed: {path}. " +
                        $"HTTP {(int)ex.StatusCode}. " +
                        $"Attempt {attempt}/{maxAttempts}. " +
                        $"Retrying in {delay.TotalSeconds:F1}s.");
                    await Task.Delay(delay, token);
                }
            }
            throw new InvalidOperationException(
                $"ModelSelection artifact extraction failed after {maxAttempts} attempts: {path}");
        }
        finally
        {
            ExtractGate.Release();
        }
    }

    private static async Task DownloadAndSaveSelectionArtifactAsync(
        ParallelModelClient client,
        Guid modelId,
        Guid jobId,
        Guid blobId,
        string artifactPath,
        string computeSize,
        string encryptionKey,
        Func<string, string> next,
        CancellationToken cancellationToken)
    {
        Assert.NotEqual(Guid.Empty, blobId);
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(5);

        for (int attempt = 1; ; attempt++)
        {
            try
            {
                byte[] bytes = await client.ModelSelectionClient.DownloadBytesAsync(
                    modelId: modelId,
                    jobId: jobId,
                    blobId: blobId,
                    computeSize: computeSize,
                    inputEncryptionKey: encryptionKey,
                    timeout: ApiTimeout,
                    cancellationToken: cancellationToken);
                Assert.NotEmpty(bytes);
                string outputDirectory = Path.Combine(
                    TestResponseWriterHelper.GetOutputDirectory(OutputCategory), "artifacts");
                Directory.CreateDirectory(outputDirectory);
                string originalFileName = Path.GetFileName(artifactPath.Replace('\\', '/'));
                if (string.IsNullOrWhiteSpace(originalFileName))
                    originalFileName = $"{blobId:N}.bin";
                char[] invalidChars = Path.GetInvalidFileNameChars();
                string safeFileName = new string(originalFileName.Select(c =>
                    invalidChars.Contains(c) || "<>:\"/\\\\|?*".Contains(c) ? '_' : c).ToArray());
                string savedFileName = $"{next("download")}-{safeFileName}";
                string savedPath = Path.Combine(outputDirectory, savedFileName);
                await File.WriteAllBytesAsync(savedPath, bytes, cancellationToken);
                Assert.Equal(bytes, await File.ReadAllBytesAsync(savedPath, cancellationToken));
                Save(next("download-artifact"), new
                {
                    artifact_path = artifactPath,
                    uploaded_blob_id = blobId,
                    saved_file = Path.Combine("artifacts", savedFileName),
                    size_bytes = bytes.Length
                });
                Console.WriteLine($"ModelSelection artifact saved: {savedPath} ({bytes.Length} bytes)");
                return;
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"download-{attempt:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
                await NextPollAsync(deadline, $"model-selection {jobId} download {blobId}", cancellationToken);
            }
        }
    }

    private static IEnumerable<string> FindArtifactPaths(JsonElement json)
    {
        // The controller returns JsonObject; do not assume a typed result schema.
        // Only use explicitly listed artifact paths.
        if (json.ValueKind != JsonValueKind.Object)
            yield break;
        if (json.TryGetProperty("artifact_files", out JsonElement files) &&
            files.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in files.EnumerateArray())
                if (item.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(item.GetString()))
                    yield return item.GetString()!;
        }
        foreach (JsonProperty property in json.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Object)
                foreach (string child in FindArtifactPaths(property.Value))
                    yield return child;
        }
    }

    private static bool IsSuccess(string? status) =>
        status is not null && (status.Equals("success", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("succeeded", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("completed", StringComparison.OrdinalIgnoreCase));

    private static bool IsFailed(string? status) =>
        status is not null && (status.Equals("error", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("failed", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("cancelled", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("deadletter", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("dead_letter", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("dead-letter", StringComparison.OrdinalIgnoreCase));

    private static bool IsTransient(ParallelModelApiException ex) =>
        (int)ex.StatusCode is 404 or 408 or 409 or 429 or >= 500;

    private static async Task NextPollAsync(
        DateTimeOffset deadline, string stage, CancellationToken token)
    {
        if (DateTimeOffset.UtcNow >= deadline)
            throw new TimeoutException($"Timed out waiting for {stage}.");
        TimeSpan delay = deadline - DateTimeOffset.UtcNow;
        await Task.Delay(delay < PollInterval ? delay : PollInterval, token);
    }

    private static async Task WaitForSendSlotAsync(CancellationToken token)
    {
        await SendGate.WaitAsync(token);
        try
        {
            TimeSpan delay = _lastSent + MinimumSendInterval - DateTimeOffset.UtcNow;
            if (delay > TimeSpan.Zero)
                await Task.Delay(delay, token);
            _lastSent = DateTimeOffset.UtcNow;
        }
        finally { SendGate.Release(); }
    }

    private static ParallelModelModelSelectionOutputModel CreateOutput(string algorithm) => new()
    {
        Name = $"model-selection-{algorithm}.zip",
        Description = $"Integration test for {algorithm}",
        RecordType = "Generic",
        AccessTier = "Hot",
        Tags = new List<string> { "model-selection", "integration-tests", algorithm }
    };

    private static void Save<T>(string name, T data)
    {
        ArgumentNullException.ThrowIfNull(data);
        TestResponseWriterHelper.Save(OutputCategory, name, data);
    }

    private static void SaveApiError(string name, ParallelModelApiException ex)
    {
        Save(name, new
        {
            error_type = ex.GetType().FullName,
            status_code = (int)ex.StatusCode,
            error_code = ex.ErrorCode,
            detail = ex.Detail,
            trace_id = ex.TraceId,
            request_id = ex.RequestId,
            validation_errors = ex.ValidationErrors,
            retry_after = ex.RetryAfter
        });
    }

    private static async Task<ParallelModelModelSelectionSendResponseModel> SendSelectionAsync(
        string name, ParallelModelClient client, Guid modelId, DatasetFixture dataset,
        string computeSize, string encryptionKey, CancellationToken cancellationToken,
        string requestLogName)
    {
        // All branch expressions preserve each algorithm's concrete generic type.
        // Do NOT send a marker-interface-typed request: it can serialize as {}.
        return name switch
        {
            "CheckCv" => await SendTypedAsync(client, requestLogName,
                modelId,
                new CheckCvJobSendRequestModel
                {
                    Input = new CheckCvJobSendRequestModel.CheckCvInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "check_cv",
                        AlgorithmParams = new CheckCvJobSendRequestModel.CheckCvAlgorithmParamsModel
                        {
                            Cv = 3,
                            Classifier = true
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("check_cv"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "CrossValPredict" => await SendTypedAsync(client, requestLogName,
                modelId,
                new CrossValPredictJobSendRequestModel
                {
                    Input = new CrossValPredictJobSendRequestModel.CrossValPredictInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "cross_val_predict",
                        AlgorithmParams = new CrossValPredictJobSendRequestModel.CrossValPredictAlgorithmParamsModel
                        {
                            Estimator = new CrossValPredictJobSendRequestModel.CrossValPredictAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new CrossValPredictJobSendRequestModel.CrossValPredictAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            Method = "predict"
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("cross_val_predict"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "CrossValScore" => await SendTypedAsync(client, requestLogName,
                modelId,
                new CrossValScoreJobSendRequestModel
                {
                    Input = new CrossValScoreJobSendRequestModel.CrossValScoreInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "cross_val_score",
                        AlgorithmParams = new CrossValScoreJobSendRequestModel.CrossValScoreAlgorithmParamsModel
                        {
                            Estimator = new CrossValScoreJobSendRequestModel.CrossValScoreAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new CrossValScoreJobSendRequestModel.CrossValScoreAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("cross_val_score"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "CrossValidate" => await SendTypedAsync(client, requestLogName,
                modelId,
                new CrossValidateJobSendRequestModel
                {
                    Input = new CrossValidateJobSendRequestModel.CrossValidateInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "cross_validate",
                        AlgorithmParams = new CrossValidateJobSendRequestModel.CrossValidateAlgorithmParamsModel
                        {
                            Estimator = new CrossValidateJobSendRequestModel.CrossValidateAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new CrossValidateJobSendRequestModel.CrossValidateAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("cross_validate"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "FixedThresholdClassifier" => await SendTypedAsync(client, requestLogName,
                modelId,
                new FixedThresholdClassifierJobSendRequestModel
                {
                    Input = new FixedThresholdClassifierJobSendRequestModel.FixedThresholdClassifierInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "FixedThresholdClassifier",
                        AlgorithmParams = new FixedThresholdClassifierJobSendRequestModel.FixedThresholdClassifierAlgorithmParamsModel
                        {
                            Estimator = new FixedThresholdClassifierJobSendRequestModel.FixedThresholdClassifierAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new FixedThresholdClassifierJobSendRequestModel.FixedThresholdClassifierAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            Threshold = 0.5,
                            ResponseMethod = "predict_proba"
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("FixedThresholdClassifier"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "GridSearchCV" => await SendTypedAsync(client, requestLogName,
                modelId,
                new GridSearchCVJobSendRequestModel
                {
                    Input = new GridSearchCVJobSendRequestModel.GridSearchCVInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "GridSearchCV",
                        AlgorithmParams = new GridSearchCVJobSendRequestModel.GridSearchCVAlgorithmParamsModel
                        {
                            Estimator = new GridSearchCVJobSendRequestModel.GridSearchCVAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new GridSearchCVJobSendRequestModel.GridSearchCVAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            ParamGrid = new GridSearchCVJobSendRequestModel.GridSearchCVAlgorithmParamsParamGridModel
                            {
                                C = new List<double> { 0.1, 1.0, 10.0 }
                            }
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("GridSearchCV"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "HalvingGridSearchCV" => await SendTypedAsync(client, requestLogName,
                modelId,
                new HalvingGridSearchCVJobSendRequestModel
                {
                    Input = new HalvingGridSearchCVJobSendRequestModel.HalvingGridSearchCVInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "HalvingGridSearchCV",
                        AlgorithmParams = new HalvingGridSearchCVJobSendRequestModel.HalvingGridSearchCVAlgorithmParamsModel
                        {
                            Estimator = new HalvingGridSearchCVJobSendRequestModel.HalvingGridSearchCVAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new HalvingGridSearchCVJobSendRequestModel.HalvingGridSearchCVAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            ParamGrid = new HalvingGridSearchCVJobSendRequestModel.HalvingGridSearchCVAlgorithmParamsParamGridModel
                            {
                                C = new List<double> { 0.1, 1.0, 10.0 }
                            }
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("HalvingGridSearchCV"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "HalvingRandomSearchCV" => await SendTypedAsync(client, requestLogName,
                modelId,
                new HalvingRandomSearchCVJobSendRequestModel
                {
                    Input = new HalvingRandomSearchCVJobSendRequestModel.HalvingRandomSearchCVInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "HalvingRandomSearchCV",
                        AlgorithmParams = new HalvingRandomSearchCVJobSendRequestModel.HalvingRandomSearchCVAlgorithmParamsModel
                        {
                            Estimator = new HalvingRandomSearchCVJobSendRequestModel.HalvingRandomSearchCVAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new HalvingRandomSearchCVJobSendRequestModel.HalvingRandomSearchCVAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            ParamDistributions = new HalvingRandomSearchCVJobSendRequestModel.HalvingRandomSearchCVAlgorithmParamsParamDistributionsModel
                            {
                                C = new List<double> { 0.1, 1.0, 10.0 }
                            },
                            NIter = 2,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("HalvingRandomSearchCV"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "KFold" => await SendTypedAsync(client, requestLogName,
                modelId,
                new KFoldJobSendRequestModel
                {
                    Input = new KFoldJobSendRequestModel.KFoldInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "KFold",
                        AlgorithmParams = new KFoldJobSendRequestModel.KFoldAlgorithmParamsModel
                        {
                            NSplits = 3,
                            Shuffle = true,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("KFold"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "LearningCurveDisplay" => await SendTypedAsync(client, requestLogName,
                modelId,
                new LearningCurveDisplayJobSendRequestModel
                {
                    Input = new LearningCurveDisplayJobSendRequestModel.LearningCurveDisplayInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "LearningCurveDisplay",
                        AlgorithmParams = new LearningCurveDisplayJobSendRequestModel.LearningCurveDisplayAlgorithmParamsModel
                        {
                            Estimator = new LearningCurveDisplayJobSendRequestModel.LearningCurveDisplayAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new LearningCurveDisplayJobSendRequestModel.LearningCurveDisplayAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            TrainSizes = new List<double> { 0.5, 0.75, 1.0 },
                            Shuffle = true,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("LearningCurveDisplay"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "LearningCurve" => await SendTypedAsync(client, requestLogName,
                modelId,
                new LearningCurveJobSendRequestModel
                {
                    Input = new LearningCurveJobSendRequestModel.LearningCurveInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "learning_curve",
                        AlgorithmParams = new LearningCurveJobSendRequestModel.LearningCurveAlgorithmParamsModel
                        {
                            Estimator = new LearningCurveJobSendRequestModel.LearningCurveAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new LearningCurveJobSendRequestModel.LearningCurveAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            TrainSizes = new List<double> { 0.5, 0.75, 1.0 },
                            Shuffle = true,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("learning_curve"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "LeaveOneOut" => await SendTypedAsync(client, requestLogName,
                modelId,
                new LeaveOneOutJobSendRequestModel
                {
                    Input = new LeaveOneOutJobSendRequestModel.LeaveOneOutInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "LeaveOneOut",
                        AlgorithmParams = new LeaveOneOutJobSendRequestModel.LeaveOneOutAlgorithmParamsModel
                        {

                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("LeaveOneOut"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "LeavePOut" => await SendTypedAsync(client, requestLogName,
                modelId,
                new LeavePOutJobSendRequestModel
                {
                    Input = new LeavePOutJobSendRequestModel.LeavePOutInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "LeavePOut",
                        AlgorithmParams = new LeavePOutJobSendRequestModel.LeavePOutAlgorithmParamsModel
                        {
                            P = 2
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("LeavePOut"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "ParameterGrid" => await SendTypedAsync(client, requestLogName,
                modelId,
                new ParameterGridJobSendRequestModel
                {
                    Input = new ParameterGridJobSendRequestModel.ParameterGridInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "ParameterGrid",
                        AlgorithmParams = new ParameterGridJobSendRequestModel.ParameterGridAlgorithmParamsModel
                        {
                            ParamGrid = new ParameterGridJobSendRequestModel.ParameterGridAlgorithmParamsParamGridModel
                            {
                                C = new List<double> { 0.1, 1.0, 10.0 }
                            }
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("ParameterGrid"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "ParameterSampler" => await SendTypedAsync(client, requestLogName,
                modelId,
                new ParameterSamplerJobSendRequestModel
                {
                    Input = new ParameterSamplerJobSendRequestModel.ParameterSamplerInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "ParameterSampler",
                        AlgorithmParams = new ParameterSamplerJobSendRequestModel.ParameterSamplerAlgorithmParamsModel
                        {
                            ParamDistributions = new ParameterSamplerJobSendRequestModel.ParameterSamplerAlgorithmParamsParamDistributionsModel
                            {
                                C = new List<double> { 0.1, 1.0, 10.0 }
                            },
                            NIter = 2,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("ParameterSampler"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "PermutationTestScore" => await SendTypedAsync(client, requestLogName,
                modelId,
                new PermutationTestScoreJobSendRequestModel
                {
                    Input = new PermutationTestScoreJobSendRequestModel.PermutationTestScoreInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "permutation_test_score",
                        AlgorithmParams = new PermutationTestScoreJobSendRequestModel.PermutationTestScoreAlgorithmParamsModel
                        {
                            Estimator = new PermutationTestScoreJobSendRequestModel.PermutationTestScoreAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new PermutationTestScoreJobSendRequestModel.PermutationTestScoreAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            NPermutations = 5,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("permutation_test_score"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "RandomizedSearchCV" => await SendTypedAsync(client, requestLogName,
                modelId,
                new RandomizedSearchCVJobSendRequestModel
                {
                    Input = new RandomizedSearchCVJobSendRequestModel.RandomizedSearchCVInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "RandomizedSearchCV",
                        AlgorithmParams = new RandomizedSearchCVJobSendRequestModel.RandomizedSearchCVAlgorithmParamsModel
                        {
                            Estimator = new RandomizedSearchCVJobSendRequestModel.RandomizedSearchCVAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new RandomizedSearchCVJobSendRequestModel.RandomizedSearchCVAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            ParamDistributions = new RandomizedSearchCVJobSendRequestModel.RandomizedSearchCVAlgorithmParamsParamDistributionsModel
                            {
                                C = new List<double> { 0.1, 1.0, 10.0 }
                            },
                            NIter = 2,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("RandomizedSearchCV"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "RepeatedKFold" => await SendTypedAsync(client, requestLogName,
                modelId,
                new RepeatedKFoldJobSendRequestModel
                {
                    Input = new RepeatedKFoldJobSendRequestModel.RepeatedKFoldInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "RepeatedKFold",
                        AlgorithmParams = new RepeatedKFoldJobSendRequestModel.RepeatedKFoldAlgorithmParamsModel
                        {
                            NSplits = 3,
                            NRepeats = 2,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("RepeatedKFold"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "RepeatedStratifiedKFold" => await SendTypedAsync(client, requestLogName,
                modelId,
                new RepeatedStratifiedKFoldJobSendRequestModel
                {
                    Input = new RepeatedStratifiedKFoldJobSendRequestModel.RepeatedStratifiedKFoldInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "RepeatedStratifiedKFold",
                        AlgorithmParams = new RepeatedStratifiedKFoldJobSendRequestModel.RepeatedStratifiedKFoldAlgorithmParamsModel
                        {
                            NSplits = 3,
                            NRepeats = 2,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("RepeatedStratifiedKFold"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "ShuffleSplit" => await SendTypedAsync(client, requestLogName,
                modelId,
                new ShuffleSplitJobSendRequestModel
                {
                    Input = new ShuffleSplitJobSendRequestModel.ShuffleSplitInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "ShuffleSplit",
                        AlgorithmParams = new ShuffleSplitJobSendRequestModel.ShuffleSplitAlgorithmParamsModel
                        {
                            NSplits = 3,
                            TestSize = 0.25,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("ShuffleSplit"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "StratifiedKFold" => await SendTypedAsync(client, requestLogName,
                modelId,
                new StratifiedKFoldJobSendRequestModel
                {
                    Input = new StratifiedKFoldJobSendRequestModel.StratifiedKFoldInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "StratifiedKFold",
                        AlgorithmParams = new StratifiedKFoldJobSendRequestModel.StratifiedKFoldAlgorithmParamsModel
                        {
                            NSplits = 3,
                            Shuffle = true,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("StratifiedKFold"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "StratifiedShuffleSplit" => await SendTypedAsync(client, requestLogName,
                modelId,
                new StratifiedShuffleSplitJobSendRequestModel
                {
                    Input = new StratifiedShuffleSplitJobSendRequestModel.StratifiedShuffleSplitInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "StratifiedShuffleSplit",
                        AlgorithmParams = new StratifiedShuffleSplitJobSendRequestModel.StratifiedShuffleSplitAlgorithmParamsModel
                        {
                            NSplits = 3,
                            TestSize = 0.25,
                            RandomState = 42
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("StratifiedShuffleSplit"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "TimeSeriesSplit" => await SendTypedAsync(client, requestLogName,
                modelId,
                new TimeSeriesSplitJobSendRequestModel
                {
                    Input = new TimeSeriesSplitJobSendRequestModel.TimeSeriesSplitInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "TimeSeriesSplit",
                        AlgorithmParams = new TimeSeriesSplitJobSendRequestModel.TimeSeriesSplitAlgorithmParamsModel
                        {
                            NSplits = 3
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("TimeSeriesSplit"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "TrainTestSplit" => await SendTypedAsync(client, requestLogName,
                modelId,
                new TrainTestSplitJobSendRequestModel
                {
                    Input = new TrainTestSplitJobSendRequestModel.TrainTestSplitInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "train_test_split",
                        AlgorithmParams = new TrainTestSplitJobSendRequestModel.TrainTestSplitAlgorithmParamsModel
                        {
                            TestSize = 0.25,
                            RandomState = 42,
                            Shuffle = true,
                            Stratify = true
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = new TrainTestSplitJobSendRequestModel.TrainTestSplitInputEvaluationModel
                        {
                            TestSize = 0.25,
                            RandomState = 42,
                            Shuffle = true,
                            Stratify = true
                        }
                    },
                    Output = CreateOutput("train_test_split"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "TunedThresholdClassifierCV" => await SendTypedAsync(client, requestLogName,
                modelId,
                new TunedThresholdClassifierCVJobSendRequestModel
                {
                    Input = new TunedThresholdClassifierCVJobSendRequestModel.TunedThresholdClassifierCVInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "TunedThresholdClassifierCV",
                        AlgorithmParams = new TunedThresholdClassifierCVJobSendRequestModel.TunedThresholdClassifierCVAlgorithmParamsModel
                        {
                            Estimator = new TunedThresholdClassifierCVJobSendRequestModel.TunedThresholdClassifierCVAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new TunedThresholdClassifierCVJobSendRequestModel.TunedThresholdClassifierCVAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            Thresholds = 10,
                            StoreCvResults = false,
                            ResponseMethod = "predict_proba"
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("TunedThresholdClassifierCV"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "ValidationCurveDisplay" => await SendTypedAsync(client, requestLogName,
                modelId,
                new ValidationCurveDisplayJobSendRequestModel
                {
                    Input = new ValidationCurveDisplayJobSendRequestModel.ValidationCurveDisplayInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "ValidationCurveDisplay",
                        AlgorithmParams = new ValidationCurveDisplayJobSendRequestModel.ValidationCurveDisplayAlgorithmParamsModel
                        {
                            Estimator = new ValidationCurveDisplayJobSendRequestModel.ValidationCurveDisplayAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new ValidationCurveDisplayJobSendRequestModel.ValidationCurveDisplayAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            ParamName = "C",
                            ParamRange = new List<double> { 0.1, 1.0, 10.0 }
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("ValidationCurveDisplay"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            "ValidationCurve" => await SendTypedAsync(client, requestLogName,
                modelId,
                new ValidationCurveJobSendRequestModel
                {
                    Input = new ValidationCurveJobSendRequestModel.ValidationCurveInputModel
                    {
                        InputBlobId = dataset.BlobId,
                        FeatureColumns = dataset.FeatureColumns.ToList(),
                        FileFormat = dataset.FileFormat,
                        AlgorithmType = "validation_curve",
                        AlgorithmParams = new ValidationCurveJobSendRequestModel.ValidationCurveAlgorithmParamsModel
                        {
                            Estimator = new ValidationCurveJobSendRequestModel.ValidationCurveAlgorithmParamsEstimatorModel
                            {
                                Type = "LogisticRegression",
                                Params = new ValidationCurveJobSendRequestModel.ValidationCurveAlgorithmParamsEstimatorModelParamsModel
                                {
                                    MaxIter = 300
                                }
                            },
                            Cv = 3,
                            NJobs = 1,
                            ParamName = "C",
                            ParamRange = new List<double> { 0.1, 1.0, 10.0 }
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = null
                    },
                    Output = CreateOutput("validation_curve"),
                    RequestTimeoutSeconds = 300
                },
                computeSize, encryptionKey, encryptionKey, ApiTimeout, cancellationToken),
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unsupported ModelSelection test")
        };
    }

    private static async Task<ParallelModelModelSelectionSendResponseModel> SendTypedAsync<TRequest>(
        ParallelModelClient client, string requestLogName, Guid modelId,
        TRequest request, string size, string inputKey, string outputKey,
        TimeSpan timeout, CancellationToken token)
        where TRequest : class, IParallelModelModelSelectionSendRequest
    {
        Save(requestLogName, request);
        return await client.ModelSelectionClient.SendAsync(
            modelId, request, size, inputKey, outputKey, timeout, token);
    }
}
