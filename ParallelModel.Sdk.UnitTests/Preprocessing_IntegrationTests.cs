using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.ML.Impute.Models;
using ParallelModel.Sdk.ML.Impute.Models.Requests;
using ParallelModel.Sdk.ML.ModelSelection.Models;
using ParallelModel.Sdk.ML.ModelSelection.Models.Requests;
using ParallelModel.Sdk.ML.Preprocessing.Models;
using ParallelModel.Sdk.ML.Preprocessing.Models.Requests;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests
{
    public sealed class Preprocessing_IntegrationTests
    {
        private const string OutputCategory = TestResponseWriterHelper.Preprocessing;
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

        public static TheoryData<string, string> PreprocessingRequests => new()
    {
        { "TrainTestSplit", "classification" },
        { "TrainTestSplit", "regression" }
    };

        private sealed record SelectionArtifact(
            Guid BlobId,
            string ArtifactPath,
            string FileFormat,
            IReadOnlyList<string> FeatureColumns,
            Guid SelectionJobId,
            string? TargetColumn,
            string DatasetProfile);

        private sealed record PreprocessingInput(
            Guid BlobId,
            Guid ImputeJobId,
            string ImputeAlgorithm,
            string ArtifactPath,
            string FileFormat,
            IReadOnlyList<string> NumericColumns,
            IReadOnlyList<string> NonNegativeColumns,
            IReadOnlyList<string> VaryingColumns,
            IReadOnlyList<string> DiscreteColumns,
            string? TargetColumn,
            IReadOnlyList<int> TargetClasses,
            int RowCount,
            string DatasetProfile);

        private static readonly string[] PreprocessingAlgorithms =
        {
        "FunctionTransformer", "KBinsDiscretizer", "label_binarize",
        "normalize", "OneHotEncoder", "QuantileTransformer", "StandardScaler"
    };

        private static readonly string[] ImputeAlgorithms =
        {
        "SimpleImputer", "KNNImputer", "IterativeImputer", "MissingIndicator"
    };

        [Theory]
        [MemberData(nameof(PreprocessingRequests))]
        public async Task DatasetThenModelSelectionThenImputeThenPreprocessingWorkflow(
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

            string prefix = $"Preprocessing-{datasetProfile}-{selectionName}";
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
                    bool targetAvailable = false;
                    string reason = string.Empty;
                    if (format is null)
                        reason = "Not a supported CSV/TSV tabular input";
                    else
                    {
                        string header = FirstCsvLine(bytes);
                        List<string> columns = format == "tsv"
                            ? header.Split('\t').ToList()
                            : ParseCsvHeader(header);
                        targetAvailable = columns.Contains(dataset.TargetColumn);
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
                        target_column_available = targetAvailable,
                        eligible_for_impute = eligible,
                        skipped_reason = eligible ? null : reason,
                        bytes_downloaded = bytes.Length
                    });
                    if (eligible)
                    {
                        inputs.Add(new SelectionArtifact(extraction.UploadedBlobId,
                            artifactPath, format!, matchedFeatures, selectionJobId,
                            targetAvailable ? dataset.TargetColumn : null, dataset.Profile));
                    }
                }
                Assert.True(inputs.Count > 0,
                    "No compatible tabular CSV/TSV artifacts were produced by ModelSelection. " +
                    "All artifacts were extracted and logged; no arbitrary model/graph blobs " +
                    "will be passed as Impute input_blob_id.");

                // 3) Impute: EACH compatible ModelSelection artifact -> EACH Impute algorithm.
                // 4) Preprocessing: EACH eligible Impute output -> EACH applicable preprocessing algorithm.
                List<string> failures = new();
                List<string> skipped = new();
                int imputeAttempts = 0;
                int preprocessingAttempts = 0;
                int preprocessingSucceeded = 0;
                foreach (SelectionArtifact artifact in inputs)
                {
                    int artifactIndex = selectionPaths.IndexOf(artifact.ArtifactPath) + 1;
                    foreach (string imputeAlgorithm in ImputeAlgorithms)
                    {
                        imputeAttempts++;
                        string runPrefix =
                            $"Preprocessing-{datasetProfile}-{selectionName}-artifact-{artifactIndex:000}-Impute-{imputeAlgorithm}";
                        int runSerial = 0;
                        string NextRun(string step) => $"{runPrefix}-{++runSerial:000}-{step}";
                        List<PreprocessingInput> imputeInputs;
                        try
                        {
                            imputeInputs = await RunImputeWorkflowAsync(
                                imputeAlgorithm, client, modelId, artifact,
                                computeSize, encryptionKey, failures, NextRun, cancellationToken);
                        }
                        catch (ParallelModelApiException ex)
                        {
                            SaveApiError(NextRun("error"), ex);
                            failures.Add($"{artifact.ArtifactPath} -> {imputeAlgorithm}: HTTP {(int)ex.StatusCode}");
                            continue;
                        }
                        catch (Exception ex) when (ex is not OperationCanceledException)
                        {
                            TestResponseWriterHelper.SaveException(OutputCategory,
                                NextRun("error"), ex, source: "live-api");
                            failures.Add($"{artifact.ArtifactPath} -> {imputeAlgorithm}: {ex.Message}");
                            continue;
                        }

                        if (imputeInputs.Count == 0)
                        {
                            skipped.Add($"{artifact.ArtifactPath} -> {imputeAlgorithm}: no numeric compatible CSV output");
                            continue;
                        }
                        foreach (PreprocessingInput preprocessingInput in imputeInputs)
                        {
                            foreach (string preprocessingAlgorithm in PreprocessingAlgorithms)
                            {
                                if (!CanPreprocess(preprocessingAlgorithm, preprocessingInput, out string why))
                                {
                                    Save(NextRun($"preprocessing-{preprocessingAlgorithm}-skipped"), new
                                    {
                                        preprocessing_algorithm = preprocessingAlgorithm,
                                        input_artifact = preprocessingInput.ArtifactPath,
                                        input_blob_id = preprocessingInput.BlobId,
                                        skipped_reason = why
                                    });
                                    skipped.Add($"{imputeAlgorithm}/{preprocessingInput.ArtifactPath}/{preprocessingAlgorithm}: {why}");
                                    continue;
                                }
                                preprocessingAttempts++;
                                string preprocessingPrefix =
                                    $"{runPrefix}-{SafeComponent(preprocessingInput.ArtifactPath)}-{preprocessingAlgorithm}";
                                int preprocessingSerial = 0;
                                string NextPreprocessing(string step) =>
                                    $"{preprocessingPrefix}-{++preprocessingSerial:000}-{step}";
                                try
                                {
                                    await RunPreprocessingWorkflowAsync(
                                        preprocessingAlgorithm, client, modelId, preprocessingInput,
                                        computeSize, encryptionKey, NextPreprocessing, cancellationToken);
                                    preprocessingSucceeded++;
                                }
                                catch (ParallelModelApiException ex)
                                {
                                    SaveApiError(NextPreprocessing("error"), ex);
                                    failures.Add($"{imputeAlgorithm}/{preprocessingInput.ArtifactPath} -> " +
                                        $"{preprocessingAlgorithm}: HTTP {(int)ex.StatusCode}");
                                }
                                catch (Exception ex) when (ex is not OperationCanceledException)
                                {
                                    TestResponseWriterHelper.SaveException(OutputCategory,
                                        NextPreprocessing("error"), ex, source: "live-api");
                                    failures.Add($"{imputeAlgorithm}/{preprocessingInput.ArtifactPath} -> " +
                                        $"{preprocessingAlgorithm}: {ex.Message}");
                                }
                            }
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
                    impute_workflow_attempts = imputeAttempts,
                    preprocessing_algorithms = PreprocessingAlgorithms,
                    preprocessing_workflow_attempts = preprocessingAttempts,
                    preprocessing_succeeded = preprocessingSucceeded,
                    skipped,
                    failures
                });
                Assert.True(preprocessingAttempts > 0,
                    "No eligible preprocessing inputs or algorithms were found in the downloaded Impute artifacts.");
                Assert.True(failures.Count == 0,
                    "Impute/Preprocessing workflow(s) failed: " + string.Join(" | ", failures));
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
                    Name = $"preprocessing-dataset-{profile}.zip",
                    Description = $"Generated for Dataset->ModelSelection->Impute->Preprocessing tests: {profile}",
                    RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                    AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                    Tags = new List<string> { "dataset", "model-selection", "impute", "preprocessing", "integration-tests", profile }
                }
            };
        }

        private static async Task<DatasetFixture> GenerateDatasetAsync(
            string profile, ParallelModelClient client, Guid modelId,
            string computeSize, string encryptionKey, CancellationToken token)
        {
            string prefix = $"Dataset-for-Preprocessing-{profile}";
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
            text = text.TrimStart('\uFEFF');
            int end = text.IndexOfAny(new[] { '\r', '\n' });
            return end < 0 ? text : text[..end];
        }

        private static List<string> ParseCsvHeader(string line)
        {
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

        private static async Task<List<PreprocessingInput>> RunImputeWorkflowAsync(
            string algorithm,
            ParallelModelClient client,
            Guid modelId,
            SelectionArtifact source,
            string computeSize,
            string encryptionKey,
            List<string> artifactFailures,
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

            List<PreprocessingInput> candidateInputs = new();
            List<string> extractionErrors = new();
            int downloadedArtifacts = 0;
            foreach (string path in paths)
            {
                try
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
                    byte[] bytes = await DownloadAndSaveImputeArtifactAsync(
                         client, modelId, imputeJobId, extracted.UploadedBlobId,
                         path, computeSize, encryptionKey, next, token);
                    downloadedArtifacts++;
                    PreprocessingInput? candidate = InspectImputeArtifact(
                         path, bytes, extracted.UploadedBlobId, imputeJobId,
                         algorithm, source.TargetColumn, source.DatasetProfile, out string reason);
                    Save(next("preprocessing-eligibility"), new
                    {
                        impute_job_id = imputeJobId,
                        artifact_path = path,
                        uploaded_blob_id = extracted.UploadedBlobId,
                        eligible = candidate is not null,
                        reason,
                        numeric_columns = candidate?.NumericColumns,
                        target_column = candidate?.TargetColumn,
                        rows = candidate?.RowCount
                    });
                    if (candidate is not null)
                        candidateInputs.Add(candidate);
                }
                catch (ParallelModelApiException ex)
                {
                    SaveApiError(next("impute-artifact-error"), ex);
                    string failure = $"Impute {imputeJobId} artifact '{path}' HTTP {(int)ex.StatusCode}";
                    artifactFailures.Add(failure);
                    extractionErrors.Add(failure);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    TestResponseWriterHelper.SaveException(OutputCategory,
                        next("impute-artifact-error"), ex, source: "live-api");
                    string failure = $"Impute {imputeJobId} artifact '{path}': {ex.Message}";
                    artifactFailures.Add(failure);
                    extractionErrors.Add(failure);
                }
            }
            Save(next("impute-artifacts-summary"), new
            {
                impute_algorithm = algorithm,
                impute_job_id = imputeJobId,
                artifact_count = paths.Count,
                extracted_and_downloaded_artifacts = downloadedArtifacts,
                artifact_download_failures = extractionErrors,
                artifact_paths = paths,
                eligible_preprocessing_inputs = candidateInputs.Select(x => new
                {
                    x.ArtifactPath,
                    x.BlobId,
                    x.NumericColumns,
                    x.RowCount
                }).ToList()
            });
            return candidateInputs;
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

        private static async Task<byte[]> DownloadAndSaveImputeArtifactAsync(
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
                    return bytes;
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



        [Fact]
        public void ImputeArtifactEligibility_SelectsNumericCsvAndObservedClasses()
        {
            byte[] csv = Encoding.UTF8.GetBytes(
                "feature_a,feature_b,label\n0,2.25,0\n1,3.25,1\n0,4.25,1\n");
            PreprocessingInput? input = InspectImputeArtifact("imputed.csv", csv,
                Guid.NewGuid(), Guid.NewGuid(), "SimpleImputer", "label",
                "classification", out string reason);
            Assert.NotNull(input);
            Assert.Equal("feature_a,feature_b", string.Join(",", input.NumericColumns));
            Assert.Equal("feature_a", string.Join(",", input.DiscreteColumns));
            Assert.Equal("0,1", string.Join(",", input.TargetClasses));
            Assert.True(CanPreprocess("label_binarize", input, out _), reason);
            Assert.True(CanPreprocess("FunctionTransformer", input, out _), reason);
        }

        [Theory]
        [InlineData("model.joblib")]
        [InlineData("feature_names.csv")]
        [InlineData("row_partitions.csv")]
        [InlineData("result.json")]
        public void ImputeArtifactEligibility_DoesNotSendMetadataAsInput(string filename)
        {
            byte[] bytes = Encoding.UTF8.GetBytes("feature\n1\n2\n");
            PreprocessingInput? input = InspectImputeArtifact(filename, bytes,
                Guid.NewGuid(), Guid.NewGuid(), "SimpleImputer", null,
                "classification", out _);
            Assert.Null(input);
        }

        private static string SafeComponent(string path) =>
            new string(Path.GetFileNameWithoutExtension(path.Replace('\\', '/'))
                .Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '_')
                .ToArray());

        private static PreprocessingInput? InspectImputeArtifact(
            string artifactPath, byte[] bytes, Guid blobId, Guid jobId,
            string algorithm, string? upstreamTarget, string profile,
            out string reason)
        {
            string name = Path.GetFileName(artifactPath.Replace('\\', '/'));
            if (!new[] { "imputed.csv", "predictions.csv", "missingness.csv" }
                    .Contains(name, StringComparer.OrdinalIgnoreCase))
            {
                reason = "Not a supported numeric imputation output (metadata/model files excluded)";
                return null;
            }
            if (bytes.Length == 0)
            {
                reason = "Downloaded artifact is empty";
                return null;
            }
            List<List<string>> rows;
            try
            {
                rows = ParseDelimitedRecords(bytes, ',');
            }
            catch (Exception ex) when (ex is FormatException or DecoderFallbackException)
            {
                reason = $"CSV decoding failed: {ex.Message}";
                return null;
            }
            if (rows.Count < 3) // one header + at least two data rows
            {
                reason = "CSV needs a header and at least two data rows";
                return null;
            }
            List<string> headers = rows[0];
            List<List<string>> dataRows = rows.Skip(1).ToList();
            if (headers.Any(string.IsNullOrWhiteSpace) ||
                headers.Distinct(StringComparer.Ordinal).Count() != headers.Count ||
                dataRows.Any(row => row.Count != headers.Count))
            {
                reason = "Missing/duplicate headers or inconsistent CSV row widths";
                return null;
            }

            List<string> numeric = new();
            List<string> nonNegative = new();
            List<string> varying = new();
            List<string> discrete = new();
            string? target = upstreamTarget is not null && headers.Contains(upstreamTarget)
                ? upstreamTarget : null;
            List<int> targetClasses = new();
            for (int index = 0; index < headers.Count; index++)
            {
                string header = headers[index];
                HashSet<double> values = new();
                bool validNumeric = true;
                bool isNonNegative = true;
                bool isDiscrete = true;
                HashSet<int> integerClasses = new();
                foreach (List<string> row in dataRows)
                {
                    if (!double.TryParse(row[index], NumberStyles.Float,
                            CultureInfo.InvariantCulture, out double value) ||
                        !double.IsFinite(value))
                    {
                        validNumeric = false;
                        break;
                    }
                    values.Add(value);
                    if (value < 0)
                        isNonNegative = false;
                    if (value != Math.Truncate(value) || value < int.MinValue ||
                        value > int.MaxValue)
                        isDiscrete = false;
                    else
                        integerClasses.Add((int)value);
                }
                if (!validNumeric)
                    continue;
                if (header == target)
                {
                    if (isDiscrete && integerClasses.Count >= 2)
                        targetClasses = integerClasses.OrderBy(x => x).ToList();
                    continue;
                }
                numeric.Add(header);
                if (isNonNegative)
                    nonNegative.Add(header);
                if (values.Count >= 2)
                    varying.Add(header);
                if (isDiscrete && integerClasses.Count <= 10)
                    discrete.Add(header);
            }
            if (numeric.Count == 0)
            {
                reason = "No complete finite numeric feature columns in downloaded CSV";
                return null;
            }
            reason = $"{numeric.Count} numeric feature columns and {dataRows.Count} data rows";
            return new PreprocessingInput(blobId, jobId, algorithm, artifactPath, "csv",
                numeric, nonNegative, varying, discrete, target,
                targetClasses, dataRows.Count, profile);
        }

        private static List<List<string>> ParseDelimitedRecords(byte[] bytes, char delimiter)
        {
            string text = new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF');
            List<List<string>> rows = new();
            List<string> row = new();
            StringBuilder field = new();
            bool quoted = false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '"')
                {
                    if (quoted && i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                        quoted = !quoted;
                }
                else if (ch == delimiter && !quoted)
                {
                    row.Add(field.ToString());
                    field.Clear();
                }
                else if ((ch == '\n' || ch == '\r') && !quoted)
                {
                    row.Add(field.ToString());
                    field.Clear();
                    if (row.Any(x => !string.IsNullOrWhiteSpace(x)))
                        rows.Add(row);
                    row = new List<string>();
                    if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                        i++;
                }
                else
                    field.Append(ch);
            }
            if (quoted)
                throw new FormatException("Unterminated CSV quoted field.");
            row.Add(field.ToString());
            if (row.Any(x => !string.IsNullOrWhiteSpace(x)))
                rows.Add(row);
            return rows;
        }

        private static bool CanPreprocess(
            string algorithm, PreprocessingInput input, out string reason)
        {
            reason = string.Empty;
            switch (algorithm)
            {
                case "FunctionTransformer" when input.NonNegativeColumns.Count == 0:
                    reason = "log1p requires nonnegative numeric feature columns";
                    return false;
                case "KBinsDiscretizer" when input.VaryingColumns.Count == 0:
                    reason = "Requires a numeric column with at least two unique values";
                    return false;
                case "label_binarize" when input.DatasetProfile != "classification" ||
                                                input.TargetColumn is null ||
                                                input.TargetClasses.Count < 2:
                    reason = "Requires a present integer classification target with at least two classes";
                    return false;
                case "OneHotEncoder" when input.DiscreteColumns.Count == 0:
                    reason = "Requires an integer-valued low-cardinality feature (up to 10 values)";
                    return false;
                case "QuantileTransformer" when input.RowCount < 2:
                    reason = "Requires at least two data rows";
                    return false;
            }
            return true;
        }

        private static ParallelModelPreprocessingOutputModel CreatePreprocessingOutput(
            string algorithm, string imputeArtifact) => new()
            {
                Name = $"preprocessing-{algorithm}-{Path.GetFileNameWithoutExtension(imputeArtifact)}.zip",
                Description = $"Preprocessing {algorithm} on Impute artifact {imputeArtifact}",
                RecordType = "Generic",
                AccessTier = "Hot",
                Tags = new List<string> { "preprocessing", "impute", "integration-tests", algorithm }
            };

        private static async Task RunPreprocessingWorkflowAsync(
            string algorithm, ParallelModelClient client, Guid modelId,
            PreprocessingInput input, string computeSize, string encryptionKey,
            Func<string, string> next, CancellationToken token)
        {
            Save(next("input-handoff"), new
            {
                source_impute_job_id = input.ImputeJobId,
                source_impute_algorithm = input.ImputeAlgorithm,
                source_impute_artifact_path = input.ArtifactPath,
                input_blob_id = input.BlobId,
                input_file_format = input.FileFormat,
                feature_columns = input.NumericColumns,
                target_column = input.TargetColumn,
                target_classes = input.TargetClasses,
                rows = input.RowCount,
                preprocessing_algorithm = algorithm
            });
            await WaitForSendSlotAsync(token);
            ParallelModelPreprocessingSendResponseModel sent = await SendPreprocessingAsync(
                algorithm, client, modelId, input, computeSize,
                encryptionKey, next("request"), token);
            Save(next("send-response"), sent);
            Assert.Equal("published", sent.Status);
            Assert.NotEqual(Guid.Empty, sent.JobId);

            Guid jobId = sent.JobId;
            await PollPreprocessingStatusAsync(client, modelId, jobId, computeSize, next, token);
            await CollectPreprocessingLogsAsync(client, modelId, jobId, computeSize, next, token);
            ParallelModelPreprocessingResultResponseModel result =
                await PollPreprocessingResultAsync(client, modelId, jobId, computeSize,
                    encryptionKey, next, token);
            using JsonDocument document = JsonDocument.Parse(JsonSerializer.Serialize(result));
            List<string> paths = FindArtifactPaths(document.RootElement)
                .Distinct(StringComparer.Ordinal).ToList();
            Assert.True(paths.Count > 0,
                $"Preprocessing {jobId} returned no artifact_files. Inspect the saved result JSON.");
            foreach (string path in paths)
            {
                ParallelModelPreprocessingExtractResponseModel extracted =
                    await ExtractPreprocessingAsync(client, modelId, jobId, path,
                        computeSize, encryptionKey, next, token);
                Assert.NotEqual(Guid.Empty, extracted.UploadedBlobId);
                Save(next("extraction-handoff"), new
                {
                    preprocessing_algorithm = algorithm,
                    preprocessing_job_id = jobId,
                    source_impute_artifact = input.ArtifactPath,
                    artifact_path = path,
                    source_blob_id = extracted.SourceBlobId,
                    uploaded_blob_id = extracted.UploadedBlobId,
                    source_format = extracted.SourceFormat,
                    size_bytes = extracted.SizeBytes
                });
                await DownloadAndSavePreprocessingArtifactAsync(
                    client, modelId, jobId, extracted.UploadedBlobId, path,
                    computeSize, encryptionKey, next, token);
            }
            Save(next("preprocessing-artifacts-summary"), new
            {
                preprocessing_algorithm = algorithm,
                preprocessing_job_id = jobId,
                input_blob_id = input.BlobId,
                extracted_and_downloaded_artifacts = paths.Count,
                artifact_paths = paths
            });
        }

        private static async Task<ParallelModelPreprocessingSendResponseModel> SendPreprocessingAsync(
            string algorithm, ParallelModelClient client, Guid modelId,
            PreprocessingInput input, string computeSize, string encryptionKey,
            string requestLogName, CancellationToken token)
        {
            List<string> numeric = input.NumericColumns.ToList();
            List<string> changing = input.VaryingColumns.ToList();
            List<string> positive = input.NonNegativeColumns.ToList();
            List<string> discrete = input.DiscreteColumns.ToList();
            string? target = input.TargetColumn;
            string format = input.FileFormat;
            Guid blob = input.BlobId;
            switch (algorithm)
            {
                case "FunctionTransformer":
                    return await SendTypedPreprocessingAsync(client, modelId, requestLogName,
                        new FunctionTransformerJobSendRequestModel
                        {
                            Input = new FunctionTransformerJobSendRequestModel.FunctionTransformerInputModel
                            {
                                InputBlobId = blob,
                                PreprocessorType = "FunctionTransformer",
                                PreprocessorParams = new FunctionTransformerJobSendRequestModel.FunctionTransformerParams
                                {
                                    Func = "log1p",
                                    InverseFunc = "expm1"
                                },
                                FeatureColumns = positive,
                                FileFormat = format,
                                TargetColumn = target,
                                KeepOtherColumns = true,
                                GenerateGraphs = false
                            },
                            Output = CreatePreprocessingOutput(algorithm, input.ArtifactPath),
                            RequestTimeoutSeconds = 300
                        }, computeSize, encryptionKey, token);

                case "KBinsDiscretizer":
                    return await SendTypedPreprocessingAsync(client, modelId, requestLogName,
                        new KBinsDiscretizerJobSendRequestModel
                        {
                            Input = new KBinsDiscretizerJobSendRequestModel.KBinsDiscretizerInputModel
                            {
                                InputBlobId = blob,
                                PreprocessorType = "KBinsDiscretizer",
                                PreprocessorParams = new KBinsDiscretizerJobSendRequestModel.KBinsDiscretizerParams
                                {
                                    NBins = 3,
                                    RandomState = 42
                                },
                                FeatureColumns = changing,
                                FileFormat = format,
                                TargetColumn = target,
                                KeepOtherColumns = true,
                                GenerateGraphs = false
                            },
                            Output = CreatePreprocessingOutput(algorithm, input.ArtifactPath),
                            RequestTimeoutSeconds = 300
                        }, computeSize, encryptionKey, token);

                case "label_binarize":
                    return await SendTypedPreprocessingAsync(client, modelId, requestLogName,
                        new LabelBinarizeJobSendRequestModel
                        {
                            Input = new LabelBinarizeJobSendRequestModel.LabelBinarizeInputModel
                            {
                                InputBlobId = blob,
                                PreprocessorType = "label_binarize",
                                PreprocessorParams = new LabelBinarizeJobSendRequestModel.LabelBinarizeParams
                                {
                                    Classes = input.TargetClasses.ToList()
                                },
                                FeatureColumns = new List<string>(),
                                FileFormat = format,
                                TargetColumn = target!,
                                KeepOtherColumns = true,
                                GenerateGraphs = false
                            },
                            Output = CreatePreprocessingOutput(algorithm, input.ArtifactPath),
                            RequestTimeoutSeconds = 300
                        }, computeSize, encryptionKey, token);

                case "normalize":
                    return await SendTypedPreprocessingAsync(client, modelId, requestLogName,
                        new NormalizeJobSendRequestModel
                        {
                            Input = new NormalizeJobSendRequestModel.NormalizeInputModel
                            {
                                InputBlobId = blob,
                                PreprocessorType = "normalize",
                                PreprocessorParams = new NormalizeJobSendRequestModel.NormalizeParams
                                {
                                    ReturnNorm = false
                                },
                                FeatureColumns = numeric,
                                FileFormat = format,
                                TargetColumn = target,
                                KeepOtherColumns = true,
                                GenerateGraphs = false
                            },
                            Output = CreatePreprocessingOutput(algorithm, input.ArtifactPath),
                            RequestTimeoutSeconds = 300
                        }, computeSize, encryptionKey, token);

                case "OneHotEncoder":
                    return await SendTypedPreprocessingAsync(client, modelId, requestLogName,
                        new OneHotEncoderJobSendRequestModel
                        {
                            Input = new OneHotEncoderJobSendRequestModel.OneHotEncoderInputModel
                            {
                                InputBlobId = blob,
                                PreprocessorType = "OneHotEncoder",
                                PreprocessorParams = new OneHotEncoderJobSendRequestModel.OneHotEncoderParams
                                {
                                    HandleUnknown = "ignore"
                                },
                                FeatureColumns = discrete,
                                FileFormat = format,
                                TargetColumn = target,
                                KeepOtherColumns = true,
                                GenerateGraphs = false
                            },
                            Output = CreatePreprocessingOutput(algorithm, input.ArtifactPath),
                            RequestTimeoutSeconds = 300
                        }, computeSize, encryptionKey, token);

                case "QuantileTransformer":
                    return await SendTypedPreprocessingAsync(client, modelId, requestLogName,
                        new QuantileTransformerJobSendRequestModel
                        {
                            Input = new QuantileTransformerJobSendRequestModel.QuantileTransformerInputModel
                            {
                                InputBlobId = blob,
                                PreprocessorType = "QuantileTransformer",
                                PreprocessorParams = new QuantileTransformerJobSendRequestModel.QuantileTransformerParams
                                {
                                    NQuantiles = Math.Min(20, input.RowCount),
                                    RandomState = 42
                                },
                                FeatureColumns = numeric,
                                FileFormat = format,
                                TargetColumn = target,
                                KeepOtherColumns = true,
                                GenerateGraphs = false
                            },
                            Output = CreatePreprocessingOutput(algorithm, input.ArtifactPath),
                            RequestTimeoutSeconds = 300
                        }, computeSize, encryptionKey, token);

                case "StandardScaler":
                    return await SendTypedPreprocessingAsync(client, modelId, requestLogName,
                        new StandardScalerJobSendRequestModel
                        {
                            Input = new StandardScalerJobSendRequestModel.StandardScalerInputModel
                            {
                                InputBlobId = blob,
                                PreprocessorType = "StandardScaler",
                                PreprocessorParams = new StandardScalerJobSendRequestModel.StandardScalerParams(),
                                FeatureColumns = numeric,
                                FileFormat = format,
                                TargetColumn = target,
                                KeepOtherColumns = true,
                                GenerateGraphs = false
                            },
                            Output = CreatePreprocessingOutput(algorithm, input.ArtifactPath),
                            RequestTimeoutSeconds = 300
                        }, computeSize, encryptionKey, token);
                default:
                    throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm,
                        "Unsupported preprocessing algorithm in integration test.");
            }
        }

        private static async Task<ParallelModelPreprocessingSendResponseModel>
            SendTypedPreprocessingAsync<TRequest>(
                ParallelModelClient client, Guid modelId, string requestLogName,
                TRequest request, string computeSize, string key, CancellationToken token)
            where TRequest : class, IParallelModelPreprocessingSendRequest
        {
            Save(requestLogName, request);
            return await client.PreprocessingClient.SendAsync(
                modelId, request, computeSize, key, key, ApiTimeout, token);
        }

        private static async Task PollPreprocessingStatusAsync(
            ParallelModelClient client, Guid modelId, Guid jobId, string computeSize,
            Func<string, string> next, CancellationToken token)
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(9);
            for (int attempt = 1; ; attempt++)
            {
                ParallelModelPreprocessingStatusResponseModel response;
                try
                {
                    response = await client.PreprocessingClient.StatusAsync(
                        modelId, jobId, computeSize, ApiTimeout, token);
                }
                catch (ParallelModelApiException ex)
                {
                    SaveApiError(next($"status-{attempt:000}-error"), ex);
                    if (!IsTransient(ex))
                        throw;
                    await NextPollAsync(deadline, $"preprocessing {jobId} status", token);
                    continue;
                }
                Save(next($"status-{attempt:000}"), response);
                if (response is ParallelModelPreprocessingStatusResponseModel.Error err)
                    Assert.Fail($"Preprocessing {jobId} returned error status: {err.Detail}");
                var status = Assert.IsType<ParallelModelPreprocessingStatusResponseModel.Success>(response);
                Assert.Equal(jobId, status.JobId);
                if (IsSuccess(status.Status))
                    return;
                if (IsFailed(status.Status))
                    Assert.Fail($"Preprocessing {jobId} failed with status '{status.Status}'. " +
                        $"Dead-letter: {status.DeadLetterErrorDescription}");
                await NextPollAsync(deadline, $"preprocessing {jobId} success", token);
            }
        }

        private static async Task CollectPreprocessingLogsAsync(
            ParallelModelClient client, Guid modelId, Guid jobId, string computeSize,
            Func<string, string> next, CancellationToken token)
        {
            for (int attempt = 1; attempt <= 5; attempt++)
            {
                try
                {
                    IReadOnlyList<ParallelModelPreprocessingLogResponseModel> logs =
                        await client.PreprocessingClient.LogAsync(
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
            Console.WriteLine($"Preprocessing {jobId}: logs unavailable; checking result anyway.");
        }

        private static async Task<ParallelModelPreprocessingResultResponseModel>
            PollPreprocessingResultAsync(
                ParallelModelClient client, Guid modelId, Guid jobId, string computeSize,
                string key, Func<string, string> next, CancellationToken token)
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(5);
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    ParallelModelPreprocessingResultResponseModel result =
                        await client.PreprocessingClient.ResultAsync(
                            modelId: modelId,
                            jobId: jobId,
                            computeSize: computeSize,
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
                    await NextPollAsync(deadline, $"preprocessing {jobId} result", token);
                }
            }
        }

        private static async Task<ParallelModelPreprocessingExtractResponseModel>
            ExtractPreprocessingAsync(
                ParallelModelClient client, Guid modelId, Guid jobId, string path,
                string computeSize, string key, Func<string, string> next, CancellationToken token)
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
                        throw new TimeoutException($"Preprocessing artifact extraction timed out: {path}");
                    try
                    {
                        TimeSpan requestTimeout = TimeSpan.FromSeconds(
                            Math.Min(90, remaining.TotalSeconds));
                        ParallelModelPreprocessingExtractResponseModel response =
                            await client.PreprocessingClient.ExtractAsync(
                                modelId: modelId,
                                jobId: jobId,
                                fileName: path,
                                computeSize: computeSize,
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
                        double delaySeconds = Math.Min(60, 5 * Math.Pow(2, attempt - 1));
                        TimeSpan delay = TimeSpan.FromSeconds(delaySeconds) +
                            TimeSpan.FromMilliseconds(Random.Shared.Next(0, 1500));
                        TimeSpan left = deadline - DateTimeOffset.UtcNow;
                        if (left <= TimeSpan.Zero)
                            throw new TimeoutException(
                                $"Preprocessing artifact extraction timed out: {path}", ex);
                        if (delay > left)
                            delay = left;
                        await Task.Delay(delay, token);
                    }
                }
                throw new InvalidOperationException(
                    $"Preprocessing artifact extraction failed after {maxAttempts} attempts: {path}");
            }
            finally { ExtractGate.Release(); }
        }

        private static async Task DownloadAndSavePreprocessingArtifactAsync(
            ParallelModelClient client, Guid modelId, Guid jobId, Guid blobId,
            string artifactPath, string computeSize, string encryptionKey,
            Func<string, string> next, CancellationToken token)
        {
            Assert.NotEqual(Guid.Empty, blobId);
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(5);
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    byte[] bytes = await client.PreprocessingClient.DownloadBytesAsync(
                        modelId: modelId,
                        jobId: jobId,
                        blobId: blobId,
                        computeSize: computeSize,
                        inputEncryptionKey: encryptionKey,
                        timeout: ApiTimeout,
                        cancellationToken: token);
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
                    await File.WriteAllBytesAsync(savedPath, bytes, token);
                    Assert.Equal(bytes, await File.ReadAllBytesAsync(savedPath, token));
                    Save(next("download-artifact"), new
                    {
                        preprocessing_job_id = jobId,
                        artifact_path = artifactPath,
                        uploaded_blob_id = blobId,
                        saved_file = Path.Combine("artifacts", savedFileName),
                        size_bytes = bytes.Length
                    });
                    Console.WriteLine($"Preprocessing artifact saved: {savedPath} ({bytes.Length} bytes)");
                    return;
                }
                catch (ParallelModelApiException ex)
                {
                    SaveApiError(next($"download-{attempt:000}-error"), ex);
                    if (!IsTransient(ex))
                        throw;
                    await NextPollAsync(deadline,
                        $"preprocessing {jobId} download {blobId}", token);
                }
            }
        }

    }
}