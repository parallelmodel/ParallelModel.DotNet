using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.ML.Impute.Models;
using ParallelModel.Sdk.ML.Impute.Models.Requests;
using ParallelModel.Sdk.ML.ModelSelection.Models;
using ParallelModel.Sdk.ML.ModelSelection.Models.Requests;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests;

/// <summary>
/// Live end-to-end workflow:
/// Dataset (send/status/log/result/extract/download)
/// -> ModelSelection (send/status/log/result/extract/download all artifacts)
/// -> Impute (send/status/log/result/extract/download all artifacts for each suitable input).
/// Requires a live ParallelModel environment. Dataset generation is cached per profile.
/// </summary>
public sealed class Impute_IntegrationTests
{
    private const string OutputCategory = TestResponseWriterHelper.Impute;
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
        string SourcePath, string Profile);

    // Numeric CSV datasets for the Impute algorithms. TrainTestSplit produces
    // artifacts that we inspect before using as downstream imputation inputs.
    public static TheoryData<string, string> ImputeRequests => new()
    {
        { "TrainTestSplit", "classification" },
        { "TrainTestSplit", "regression" }
    };

    private sealed record SelectionArtifact(
        Guid BlobId,
        string ArtifactPath,
        string FileFormat,
        IReadOnlyList<string> FeatureColumns,
        Guid SelectionJobId);

    private static readonly string[] ImputeAlgorithms =
    {
        "SimpleImputer", "KNNImputer", "IterativeImputer", "MissingIndicator"
    };

    [Theory]
    [MemberData(nameof(ImputeRequests))]
    public async Task DatasetThenModelSelectionThenImputeWorkflow(
        string selectionName, string datasetProfile)
    {
        TestEnvironmentHelper.LoadEnvIfAvailable();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid modelId = TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
        string computeSize = TestEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
        string encryptionKey = TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");

        ParallelModelClient client = new(new DefaultParallelModelAuthenticationOptions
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

        string prefix = $"Impute-{datasetProfile}-{selectionName}";
        int fileNumber = 0;
        string Next(string step) => $"{prefix}-{++fileNumber:000}-{step}";

        try
        {
            // 1) Dataset: send -> status -> log -> result -> extract -> download
            DatasetFixture dataset = await GetDatasetAsync(
                datasetProfile, client, modelId, computeSize, encryptionKey,
                cancellationToken);
            Assert.NotEqual(Guid.Empty, dataset.BlobId);
            Save(Next("dataset-to-selection-handoff"), new
            {
                dataset_job_id = dataset.JobId,
                uploaded_blob_id = dataset.BlobId,
                file_format = dataset.FileFormat,
                feature_columns = dataset.FeatureColumns,
                target_column = dataset.TargetColumn,
                artifact_path = dataset.SourcePath
            });

            // 2) ModelSelection: send -> status -> log -> result -> extract ALL
            //    output artifacts, downloading each for examination.
            await WaitForSendSlotAsync(cancellationToken);
            ParallelModelModelSelectionSendResponseModel selectionSend =
                await SendSelectionAsync(selectionName, client, modelId, dataset,
                    computeSize, encryptionKey, cancellationToken, Next("selection-request"));
            Save(Next("selection-send-response"), selectionSend);
            Assert.Equal("published", selectionSend.Status);
            Assert.NotEqual(Guid.Empty, selectionSend.JobId);

            Guid selectionJobId = selectionSend.JobId;
            await PollSelectionStatusAsync(client, modelId, selectionJobId,
                computeSize, Next, cancellationToken);
            await CollectSelectionLogsAsync(client, modelId, selectionJobId,
                computeSize, Next, cancellationToken);
            ParallelModelModelSelectionResultResponseModel selectionResult =
                await PollSelectionResultAsync(client, modelId, selectionJobId,
                    computeSize, encryptionKey, Next, cancellationToken);

            List<string> selectionPaths = selectionResult.ArtifactFiles
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            Assert.NotEmpty(selectionPaths);

            List<SelectionArtifact> inputs = new();
            for (int index = 0; index < selectionPaths.Count; index++)
            {
                string artifactPath = selectionPaths[index];
                ParallelModelModelSelectionExtractResponseModel extraction =
                    await ExtractSelectionAsync(client, modelId, selectionJobId,
                        artifactPath, computeSize, encryptionKey, Next,
                        cancellationToken);
                Assert.NotEqual(Guid.Empty, extraction.UploadedBlobId);

                byte[] bytes = await DownloadAndSaveSelectionArtifactAsync(
                    client, modelId, selectionJobId, extraction.UploadedBlobId,
                    artifactPath, computeSize, encryptionKey, Next, cancellationToken);
                string? format = ArtifactFormat(artifactPath);
                List<string> matchedFeatures = new();
                string reason = string.Empty;
                if (format is null)
                    reason = "Not a supported CSV/TSV tabular input";
                else
                {
                    string header = FirstCsvLine(bytes);
                    List<string> columns = format == "tsv"
                        ? header.Split('\t').ToList()
                        : ParseCsvHeader(header);
                    matchedFeatures = dataset.FeatureColumns
                        .Where(columns.Contains)
                        .Distinct(StringComparer.Ordinal)
                        .ToList();
                    if (matchedFeatures.Count == 0)
                        reason = "No dataset feature columns present in artifact header";
                    else if (CountDataLines(bytes) < 1)
                        reason = "No data rows in artifact";
                }

                bool eligible = string.IsNullOrEmpty(reason);
                Save(Next("selection-extraction-handoff"), new
                {
                    artifact_index = index + 1,
                    artifact_path = artifactPath,
                    selection_job_id = selectionJobId,
                    source_blob_id = extraction.SourceBlobId,
                    uploaded_blob_id = extraction.UploadedBlobId,
                    file_format = format,
                    feature_columns = matchedFeatures,
                    eligible_for_impute = eligible,
                    skipped_reason = eligible ? null : reason,
                    bytes_downloaded = bytes.Length
                });
                if (eligible)
                {
                    inputs.Add(new SelectionArtifact(extraction.UploadedBlobId,
                        artifactPath, format!, matchedFeatures, selectionJobId));
                }
            }
            Assert.True(inputs.Count > 0,
                "No compatible tabular CSV/TSV artifacts were produced by ModelSelection. " +
                "All artifacts were extracted and logged; no arbitrary model/graph blobs " +
                "will be passed as Impute input_blob_id.");

            // 3) Impute: EACH compatible ModelSelection blob -> EACH algorithm.
            //    Every algorithm gets its own numbered log sequence and job ID.
            List<string> failures = new();
            foreach (SelectionArtifact artifact in inputs)
            {
                int artifactIndex = selectionPaths.IndexOf(artifact.ArtifactPath) + 1;
                foreach (string imputeAlgorithm in ImputeAlgorithms)
                {
                    string runPrefix =
                        $"Impute-{datasetProfile}-{selectionName}-artifact-{artifactIndex:000}-{imputeAlgorithm}";
                    int runSerial = 0;
                    string NextRun(string step) => $"{runPrefix}-{++runSerial:000}-{step}";
                    try
                    {
                        await RunImputeWorkflowAsync(imputeAlgorithm, client, modelId,
                            artifact, computeSize, encryptionKey, NextRun,
                            cancellationToken);
                    }
                    catch (ParallelModelApiException ex)
                    {
                        SaveApiError(NextRun("error"), ex);
                        failures.Add($"{artifact.ArtifactPath} -> {imputeAlgorithm}: HTTP {(int)ex.StatusCode}");
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        TestResponseWriterHelper.SaveException(OutputCategory,
                            NextRun("error"), ex, source: "live-api");
                        failures.Add($"{artifact.ArtifactPath} -> {imputeAlgorithm}: {ex.Message}");
                    }
                }
            }
            Save(Next("workflow-summary"), new
            {
                dataset_profile = datasetProfile,
                dataset_job_id = dataset.JobId,
                dataset_blob_id = dataset.BlobId,
                model_selection_algorithm = selectionName,
                model_selection_job_id = selectionJobId,
                selection_artifacts_extracted = selectionPaths.Count,
                eligible_impute_input_blobs = inputs.Count,
                impute_algorithms = ImputeAlgorithms,
                impute_workflow_attempts = inputs.Count * ImputeAlgorithms.Length,
                failures
            });
            Assert.True(failures.Count == 0,
                "Impute workflow(s) failed: " + string.Join(" | ", failures));
        }
        catch (ParallelModelApiException ex)
        {
            SaveApiError(Next("error"), ex);
            throw;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            TestResponseWriterHelper.SaveException(OutputCategory,
                Next("error"), ex, source: "live-api");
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
                Name = $"impute-dataset-{profile}.zip",
                Description = $"Generated for Dataset->ModelSelection->Impute integration tests: {profile}",
                RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                Tags = new List<string> { "dataset", "model-selection", "impute", "integration-tests", profile }
            }
        };
    }

    private static async Task<DatasetFixture> GenerateDatasetAsync(
        string profile, ParallelModelClient client, Guid modelId,
        string computeSize, string encryptionKey, CancellationToken token)
    {
        string prefix = $"Dataset-for-Impute-{profile}";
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
                format, features.ToArray(), targets[0], path, profile);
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

    private static async Task<byte[]> DownloadAndSaveSelectionArtifactAsync(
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
                return bytes;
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
                            Stratify = dataset.Profile == "classification"
                        },
                        TargetColumn = dataset.TargetColumn,
                        GenerateGraphs = false,
                        Evaluation = new TrainTestSplitJobSendRequestModel.TrainTestSplitInputEvaluationModel
                        {
                            TestSize = 0.25,
                            RandomState = 42,
                            Shuffle = true,
                            Stratify = dataset.Profile == "classification"
                        }
                    },
                    Output = CreateOutput("train_test_split"),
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

    private static string? ArtifactFormat(string path)
    {
        string extension = Path.GetExtension(path.Replace('\\', '/'));
        return extension.Equals(".csv", StringComparison.OrdinalIgnoreCase) ? "csv"
            : extension.Equals(".tsv", StringComparison.OrdinalIgnoreCase) ? "tsv"
            : null;
    }

    private static int CountDataLines(byte[] data)
    {
        string text = Encoding.UTF8.GetString(data).TrimStart('\uFEFF');
        string[] lines = text.Split('\n');
        return Math.Max(0, lines.Count(x => !string.IsNullOrWhiteSpace(x)) - 1);
    }

    private static ParallelModelImputeOutputModel CreateImputeOutput(
        string algorithm, string inputArtifact) => new()
        {
            Name = $"impute-{algorithm}-{Path.GetFileNameWithoutExtension(inputArtifact)}.zip",
            Description = $"Impute {algorithm} on ModelSelection artifact {inputArtifact}",
            RecordType = "Generic",
            AccessTier = "Hot",
            Tags = new List<string> { "impute", "model-selection", "integration-tests", algorithm }
        };

    private static async Task RunImputeWorkflowAsync(
        string algorithm,
        ParallelModelClient client,
        Guid modelId,
        SelectionArtifact source,
        string computeSize,
        string encryptionKey,
        Func<string, string> next,
        CancellationToken token)
    {
        Save(next("input-handoff"), new
        {
            source_model_selection_job_id = source.SelectionJobId,
            source_artifact_path = source.ArtifactPath,
            input_blob_id = source.BlobId,
            source_file_format = source.FileFormat,
            feature_columns = source.FeatureColumns,
            impute_algorithm = algorithm
        });
        // Send EXACT generic request type: don't send via IParallelModelImputeSendRequest.
        await WaitForSendSlotAsync(token);
        ParallelModelImputeSendResponseModel sent = await SendImputeAsync(
            algorithm, client, modelId, source, computeSize, encryptionKey,
            next("request"), token);
        Save(next("send-response"), sent);
        Assert.Equal("published", sent.Status);
        Assert.NotEqual(Guid.Empty, sent.JobId);

        Guid imputeJobId = sent.JobId;
        await PollImputeStatusAsync(client, modelId, imputeJobId,
            computeSize, next, token);
        await CollectImputeLogsAsync(client, modelId, imputeJobId,
            computeSize, next, token);
        ParallelModelImputeResultResponseModel result = await PollImputeResultAsync(
            client, modelId, imputeJobId, computeSize, encryptionKey, next, token);

        // ResultAsync uses extension-data JSON (not a rigid result schema).
        using JsonDocument resultDocument = JsonDocument.Parse(JsonSerializer.Serialize(result));
        List<string> paths = FindArtifactPaths(resultDocument.RootElement)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        Assert.True(paths.Count > 0,
            $"Impute {imputeJobId} returned no artifact_files for extraction. " +
            "Inspect the saved result response.");

        foreach (string path in paths)
        {
            ParallelModelImputeExtractResponseModel extracted = await ExtractImputeAsync(
                client, modelId, imputeJobId, path, computeSize, encryptionKey,
                next, token);
            Assert.NotEqual(Guid.Empty, extracted.UploadedBlobId);
            Save(next("extraction-handoff"), new
            {
                impute_algorithm = algorithm,
                impute_job_id = imputeJobId,
                input_blob_id = source.BlobId,
                artifact_path = path,
                source_blob_id = extracted.SourceBlobId,
                uploaded_blob_id = extracted.UploadedBlobId,
                source_format = extracted.SourceFormat,
                size_bytes = extracted.SizeBytes
            });

            // Download EVERY extracted Impute artifact, using its actual uploaded blob ID.
            // Keep numbered JSON manifests and the original binary/text file contents.
            await DownloadAndSaveImputeArtifactAsync(
                client, modelId, imputeJobId, extracted.UploadedBlobId,
                path, computeSize, encryptionKey, next, token);
        }
        Save(next("impute-artifacts-summary"), new
        {
            impute_algorithm = algorithm,
            impute_job_id = imputeJobId,
            extracted_and_downloaded_artifacts = paths.Count,
            artifact_paths = paths
        });
    }

    private static async Task<ParallelModelImputeSendResponseModel> SendImputeAsync(
        string algorithm,
        ParallelModelClient client,
        Guid modelId,
        SelectionArtifact source,
        string size,
        string key,
        string requestLogName,
        CancellationToken token)
    {
        List<string> features = source.FeatureColumns.ToList();
        List<string> missingTokens = new() { "", "NA", "NaN", "nan", "null", "?" };
        string dataType = "numeric";
        switch (algorithm)
        {
            case "SimpleImputer":
                return await SendTypedImputeAsync(client, modelId, requestLogName,
                    new SimpleImputerJobSendRequestModel
                    {
                        Input = new SimpleImputerJobSendRequestModel.SimpleImputerInputModel
                        {
                            InputBlobId = source.BlobId,
                            ClassifierType = "SimpleImputer",
                            ClassifierParams = new SimpleImputerJobSendRequestModel.SimpleImputerClassifierParamsModel
                            {
                                Strategy = "mean",
                                AddIndicator = false,
                                KeepEmptyFeatures = true
                            },
                            DataType = dataType,
                            FeatureColumns = features,
                            FileFormat = source.FileFormat,
                            MissingTokens = missingTokens,
                            Evaluation = new SimpleImputerJobSendRequestModel.SimpleImputerEvaluationModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true
                            },
                            GenerateGraphs = false
                        },
                        Output = CreateImputeOutput(algorithm, source.ArtifactPath),
                        RequestTimeoutSeconds = 300
                    }, size, key, token);

            case "KNNImputer":
                return await SendTypedImputeAsync(client, modelId, requestLogName,
                    new KNNImputerJobSendRequestModel
                    {
                        Input = new KNNImputerJobSendRequestModel.KNNImputerInputModel
                        {
                            InputBlobId = source.BlobId,
                            ClassifierType = "KNNImputer",
                            ClassifierParams = new KNNImputerJobSendRequestModel.KNNImputerClassifierParamsModel
                            {
                                NNeighbors = 3,
                                Weights = "uniform",
                                AddIndicator = false
                            },
                            DataType = dataType,
                            FeatureColumns = features,
                            FileFormat = source.FileFormat,
                            MissingTokens = missingTokens,
                            Evaluation = new KNNImputerJobSendRequestModel.KNNImputerEvaluationModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true
                            },
                            GenerateGraphs = false
                        },
                        Output = CreateImputeOutput(algorithm, source.ArtifactPath),
                        RequestTimeoutSeconds = 300
                    }, size, key, token);

            case "IterativeImputer":
                return await SendTypedImputeAsync(client, modelId, requestLogName,
                    new IterativeImputerJobSendRequestModel
                    {
                        Input = new IterativeImputerJobSendRequestModel.IterativeImputerInputModel
                        {
                            InputBlobId = source.BlobId,
                            ClassifierType = "IterativeImputer",
                            ClassifierParams = new IterativeImputerJobSendRequestModel.IterativeImputerClassifierParamsModel
                            {
                                MaxIter = 5,
                                InitialStrategy = "mean",
                                RandomState = 42,
                                AddIndicator = false
                            },
                            DataType = dataType,
                            FeatureColumns = features,
                            FileFormat = source.FileFormat,
                            MissingTokens = missingTokens,
                            Evaluation = new IterativeImputerJobSendRequestModel.IterativeImputerEvaluationModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true
                            },
                            GenerateGraphs = false
                        },
                        Output = CreateImputeOutput(algorithm, source.ArtifactPath),
                        RequestTimeoutSeconds = 300
                    }, size, key, token);

            case "MissingIndicator":
                return await SendTypedImputeAsync(client, modelId, requestLogName,
                    new MissingIndicatorJobSendRequestModel
                    {
                        Input = new MissingIndicatorJobSendRequestModel.MissingIndicatorInputModel
                        {
                            InputBlobId = source.BlobId,
                            ClassifierType = "MissingIndicator",
                            ClassifierParams = new MissingIndicatorJobSendRequestModel.MissingIndicatorClassifierParamsModel
                            {
                                Features = "all",
                                Sparse = false,
                                ErrorOnNew = false
                            },
                            DataType = dataType,
                            FeatureColumns = features,
                            FileFormat = source.FileFormat,
                            MissingTokens = missingTokens,
                            Evaluation = new MissingIndicatorJobSendRequestModel.MissingIndicatorEvaluationModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true
                            },
                            GenerateGraphs = false
                        },
                        Output = CreateImputeOutput(algorithm, source.ArtifactPath),
                        RequestTimeoutSeconds = 300
                    }, size, key, token);
            default:
                throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm,
                    "Unsupported Impute algorithm in integration test.");
        }
    }

    private static async Task<ParallelModelImputeSendResponseModel> SendTypedImputeAsync<TRequest>(
        ParallelModelClient client, Guid modelId, string requestLogName,
        TRequest request, string computeSize, string key, CancellationToken token)
        where TRequest : class, IParallelModelImputeSendRequest
    {
        Save(requestLogName, request);
        return await client.ImputeClient.SendAsync(modelId, request, computeSize,
            key, key, ApiTimeout, token);
    }

    private static async Task PollImputeStatusAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string computeSize,
        Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(9);
        for (int attempt = 1; ; attempt++)
        {
            ParallelModelImputeStatusResponseModel response;
            try
            {
                response = await client.ImputeClient.StatusAsync(
                    modelId, jobId, computeSize, ApiTimeout, token);
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"status-{attempt:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
                await NextPollAsync(deadline, $"impute {jobId} status", token);
                continue;
            }
            Save(next($"status-{attempt:000}"), response);
            if (response is ParallelModelImputeStatusResponseModel.Error err)
                Assert.Fail($"Impute {jobId} returned error status: {err.Detail}");
            ParallelModelImputeStatusResponseModel.Success status =
                Assert.IsType<ParallelModelImputeStatusResponseModel.Success>(response);
            Assert.Equal(jobId, status.JobId);
            if (IsSuccess(status.Status))
                return;
            if (IsFailed(status.Status))
                Assert.Fail($"Impute {jobId} failed with status '{status.Status}'. " +
                    $"Dead-letter: {status.DeadLetterErrorDescription}");
            await NextPollAsync(deadline, $"impute {jobId} success", token);
        }
    }

    private static async Task CollectImputeLogsAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string computeSize,
        Func<string, string> next, CancellationToken token)
    {
        for (int attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                IReadOnlyList<ParallelModelImputeLogResponseModel> logs =
                    await client.ImputeClient.LogAsync(
                        modelId, jobId, computeSize, ApiTimeout, token);
                Save(next($"log-{attempt:000}"), logs);
                if (logs.Count > 0)
                    return;
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"log-{attempt:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
            }
            if (attempt < 5)
                await Task.Delay(TimeSpan.FromSeconds(30), token);
        }
        Console.WriteLine($"Impute {jobId}: logs unavailable; checking result anyway.");
    }

    private static async Task<ParallelModelImputeResultResponseModel> PollImputeResultAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string size,
        string key, Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(5);
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                ParallelModelImputeResultResponseModel result =
                    await client.ImputeClient.ResultAsync(
                        modelId: modelId,
                        jobId: jobId,
                        computeSize: size,
                        inputEncryptionKey: key,
                        timeout: ApiTimeout,
                        cancellationToken: token);
                Save(next("result"), result);
                return result;
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"result-{attempt:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
                await NextPollAsync(deadline, $"impute {jobId} result", token);
            }
        }
    }

    private static async Task DownloadAndSaveImputeArtifactAsync(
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
                byte[] bytes = await client.ImputeClient.DownloadBytesAsync(
                    modelId: modelId,
                    jobId: jobId,
                    blobId: blobId,
                    computeSize: computeSize,
                    inputEncryptionKey: encryptionKey,
                    timeout: ApiTimeout,
                    cancellationToken: cancellationToken);
                Assert.NotEmpty(bytes);

                // The existing test writer determines the output directory.
                // Store actual artifact bytes separately from numbered JSON response logs.
                string outputDirectory = Path.Combine(
                    TestResponseWriterHelper.GetOutputDirectory(OutputCategory), "artifacts");
                Directory.CreateDirectory(outputDirectory);
                string originalFileName = Path.GetFileName(artifactPath.Replace('\\', '/'));
                if (string.IsNullOrWhiteSpace(originalFileName))
                    originalFileName = $"{blobId:N}.bin";
                char[] invalidChars = Path.GetInvalidFileNameChars();
                string safeFileName = new string(originalFileName.Select(c =>
                    invalidChars.Contains(c) || "<>:\"/\\|?*".Contains(c) ? '_' : c).ToArray());
                string savedFileName = $"{next("download")}-{safeFileName}";
                string savedPath = Path.Combine(outputDirectory, savedFileName);
                await File.WriteAllBytesAsync(savedPath, bytes, cancellationToken);
                Assert.Equal(bytes, await File.ReadAllBytesAsync(savedPath, cancellationToken));

                Save(next("download-artifact"), new
                {
                    impute_job_id = jobId,
                    artifact_path = artifactPath,
                    uploaded_blob_id = blobId,
                    saved_file = Path.Combine("artifacts", savedFileName),
                    size_bytes = bytes.Length
                });
                Console.WriteLine($"Impute artifact saved: {savedPath} ({bytes.Length} bytes)");
                return;
            }
            catch (ParallelModelApiException ex)
            {
                SaveApiError(next($"download-{attempt:000}-error"), ex);
                if (!IsTransient(ex))
                    throw;
                await NextPollAsync(deadline,
                    $"impute {jobId} download {blobId}", cancellationToken);
            }
        }
    }

    private static async Task<ParallelModelImputeExtractResponseModel> ExtractImputeAsync(
        ParallelModelClient client, Guid modelId, Guid jobId, string path,
        string size, string key, Func<string, string> next, CancellationToken token)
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
                    throw new TimeoutException($"Impute extraction timed out: {path}");
                try
                {
                    TimeSpan requestTimeout = TimeSpan.FromSeconds(
                        Math.Min(90, remaining.TotalSeconds));
                    ParallelModelImputeExtractResponseModel extracted =
                        await client.ImputeClient.ExtractAsync(
                            modelId: modelId,
                            jobId: jobId,
                            fileName: path,
                            computeSize: size,
                            inputEncryptionKey: key,
                            outputEncryptionKey: key,
                            timeout: requestTimeout,
                            cancellationToken: token);
                    Save(next("extract"), extracted);
                    return extracted;
                }
                catch (ParallelModelApiException ex)
                {
                    SaveApiError(next($"extract-{attempt:000}-error"), ex);
                    if (!IsTransient(ex) || attempt == maxAttempts)
                        throw;
                    double delaySeconds = Math.Min(60, 5 * Math.Pow(2, attempt - 1));
                    TimeSpan delay = TimeSpan.FromSeconds(delaySeconds)
                        + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 1500));
                    TimeSpan timeLeft = deadline - DateTimeOffset.UtcNow;
                    if (timeLeft <= TimeSpan.Zero)
                        throw new TimeoutException(
                            $"Impute extraction timed out: {path}", ex);
                    if (delay > timeLeft)
                        delay = timeLeft;
                    await Task.Delay(delay, token);
                }
            }
            throw new InvalidOperationException(
                $"Impute extraction failed after {maxAttempts} attempts: {path}");
        }
        finally
        {
            ExtractGate.Release();
        }
    }

}
