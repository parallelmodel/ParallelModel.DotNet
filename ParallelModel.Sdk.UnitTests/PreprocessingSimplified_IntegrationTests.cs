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
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests
{
    public sealed class PreprocessingSimplified_IntegrationTests
    {
        private const string Category = TestResponseWriterHelper.Preprocessing;
        private const string Profile = "classification";
        private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(90);
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
        private static readonly TimeSpan MinimumSendInterval = TimeSpan.FromSeconds(12);
        private static readonly SemaphoreSlim SendGate = new(1, 1);
        private static DateTimeOffset _lastSent = DateTimeOffset.MinValue;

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

        private static readonly string[] Algorithms =
        {
        "FunctionTransformer", "KBinsDiscretizer", "label_binarize",
        "normalize", "OneHotEncoder", "QuantileTransformer", "StandardScaler"
    };

        [Fact]
        public async Task OneDatasetOneTrainCsvOneImputeAllPreprocessing()
        {
            TestEnvironmentHelper.LoadEnvIfAvailable();
            CancellationToken token = TestContext.Current.CancellationToken;
            Guid modelId = TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
            string size = TestEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
            string key = TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");
            ParallelModelClient client = new(new DefaultParallelModelAuthenticationOptions
            {
                Region = TestEnvironmentHelper.Required("PARALLELMODEL_REGION"),
                ClientId = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
                ClientSecret = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
                Timeout = TimeSpan.FromSeconds(90),
                AutoRefreshToken = true,
                RefreshBeforeExpiry = TimeSpan.FromMinutes(2),
                RetryOnUnauthorized = true,
                MaxRetries = 2
            });
            int number = 0;
            string Next(string stage) => $"Preprocessing-Small-{++number:000}-{stage}";

            // DATASET: one small classification CSV, not both classification + regression.
            var datasetRequest = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
            {
                Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                {
                    AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeClassification,
                    PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                    AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                    {
                        NSamples = 64,
                        NFeatures = 8,
                        NInformative = 5,
                        NRedundant = 0,
                        NRepeated = 0,
                        NClasses = 2,
                        NClustersPerClass = 1,
                        FlipY = 0.0,
                        RandomState = 42
                    }
                },
                RequestTimeoutSeconds = 300,
                Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                {
                    Name = "preprocessing-smoke-dataset.zip",
                    Description = "Small Dataset -> TrainTestSplit -> Impute -> Preprocessing smoke test",
                    RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                    AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                    Tags = new List<string> { "preprocessing", "smoke-test" }
                }
            };
            Save(Next("dataset-request"), datasetRequest);
            await WaitToSendAsync(token);
            var datasetSent = await client.DatasetClient.SendAsync(
                modelId, datasetRequest, size, key, ApiTimeout, token);
            Save(Next("dataset-send"), datasetSent);
            Assert.Equal("published", datasetSent.Status);
            await PollAsync("dataset", async () =>
            {
                var response = await client.DatasetClient.StatusAsync(
                    modelId, datasetSent.JobId, size, ApiTimeout, token);
                Save(Next("dataset-status"), response);
                return Assert.IsType<ParallelModelDatasetStatusResponseModel.Success>(response).Status;
            }, Next, token);
            var datasetResult = await RetryAsync("dataset-result", () =>
                client.DatasetClient.ResultAsync(modelId, datasetSent.JobId, size, key, ApiTimeout, token), Next, token);
            var stats = datasetResult.Stats ?? throw new JsonException("Dataset result lacks stats");
            List<string> features = stats.FeatureColumns ?? throw new JsonException("Missing feature_columns");
            string target = stats.TargetColumns?.Single() ?? throw new JsonException("Missing single target_column");
            string datasetCsv = datasetResult.ArtifactFiles?.FirstOrDefault(p =>
                p.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                ?? throw new JsonException("Dataset result has no CSV");
            var datasetExtract = await RetryAsync("dataset-extract", () =>
                client.DatasetClient.ExtractAsync(modelId, datasetSent.JobId,
                    datasetCsv, size, key, key, ApiTimeout, token), Next, token);
            Assert.NotEqual(Guid.Empty, datasetExtract.UploadedBlobId);

            // MODEL SELECTION: use only train.csv; do not extract test.csv, graphs or indices.
            var split = new TrainTestSplitJobSendRequestModel
            {
                Input = new TrainTestSplitJobSendRequestModel.TrainTestSplitInputModel
                {
                    InputBlobId = datasetExtract.UploadedBlobId,
                    FeatureColumns = features,
                    FileFormat = "csv",
                    AlgorithmType = "train_test_split",
                    AlgorithmParams = new TrainTestSplitJobSendRequestModel.TrainTestSplitAlgorithmParamsModel
                    {
                        TestSize = 0.25,
                        RandomState = 42,
                        Shuffle = true,
                        Stratify = true
                    },
                    TargetColumn = target,
                    GenerateGraphs = false,
                    Evaluation = new TrainTestSplitJobSendRequestModel.TrainTestSplitInputEvaluationModel
                    {
                        TestSize = 0.25,
                        RandomState = 42,
                        Shuffle = true,
                        Stratify = true
                    }
                },
                Output = new ParallelModelModelSelectionOutputModel
                {
                    Name = "preprocessing-smoke-selection.zip",
                    Description = "Select training CSV",
                    RecordType = "Generic",
                    AccessTier = "Hot",
                    Tags = new List<string> { "preprocessing", "smoke-test" }
                },
                RequestTimeoutSeconds = 300
            };
            Save(Next("selection-request"), split);
            await WaitToSendAsync(token);
            var selectionSent = await client.ModelSelectionClient.SendAsync(
                modelId, split, size, key, key, ApiTimeout, token);
            Save(Next("selection-send"), selectionSent);
            Assert.Equal("published", selectionSent.Status);
            await PollAsync("model-selection", async () =>
            {
                var response = await client.ModelSelectionClient.StatusAsync(
                    modelId, selectionSent.JobId, size, ApiTimeout, token);
                Save(Next("selection-status"), response);
                return Assert.IsType<ParallelModelModelSelectionStatusResponseModel.Success>(response).Status;
            }, Next, token);
            var selectionResult = await RetryAsync("selection-result", () =>
                client.ModelSelectionClient.ResultAsync(
                    modelId: modelId,
                    jobId: selectionSent.JobId,
                    computeSize: size,
                    inputEncryptionKey: key,
                    timeout: ApiTimeout,
                    cancellationToken: token), Next, token);
            string trainPath = selectionResult.ArtifactFiles.FirstOrDefault(p =>
                string.Equals(Path.GetFileName(p.Replace('\\', '/')), "train.csv", StringComparison.OrdinalIgnoreCase))
                ?? throw new JsonException("TrainTestSplit result has no train.csv");
            var trainExtract = await RetryAsync("train-extract", () =>
                client.ModelSelectionClient.ExtractAsync(
                    modelId: modelId,
                    jobId: selectionSent.JobId,
                    fileName: trainPath,
                    computeSize: size,
                    inputEncryptionKey: key,
                    outputEncryptionKey: key,
                    timeout: ApiTimeout,
                    cancellationToken: token), Next, token);
            Assert.NotEqual(Guid.Empty, trainExtract.UploadedBlobId);
            byte[] trainBytes = await RetryAsync("train-download", () =>
                client.ModelSelectionClient.DownloadBytesAsync(modelId, selectionSent.JobId,
                    trainExtract.UploadedBlobId, size, key, ApiTimeout, token), Next, token);
            SaveFile(Next("train-download"), "train.csv", trainBytes);
            List<List<string>> trainRows = ParseDelimitedRecords(trainBytes, ',');
            List<string> trainHeaders = trainRows[0];
            Assert.True(trainRows.Count > 2 && trainHeaders.Contains(target), "train.csv requires target and data");
            foreach (string feature in features)
                Assert.Contains(feature, trainHeaders);
            int targetIndex = trainHeaders.IndexOf(target);
            int[] classes = trainRows.Skip(1)
                .Select(r => int.Parse(r[targetIndex], CultureInfo.InvariantCulture))
                .Distinct().OrderBy(x => x).ToArray();
            Assert.True(classes.Length >= 2, "train.csv must contain both classification classes");

            // IMPUTE: exactly one algorithm (SimpleImputer); extract only imputed.csv.
            var imputeRequest = new SimpleImputerJobSendRequestModel
            {
                Input = new SimpleImputerJobSendRequestModel.SimpleImputerInputModel
                {
                    InputBlobId = trainExtract.UploadedBlobId,
                    ClassifierType = "SimpleImputer",
                    ClassifierParams = new SimpleImputerJobSendRequestModel.SimpleImputerClassifierParamsModel
                    {
                        Strategy = "mean",
                        AddIndicator = false,
                        KeepEmptyFeatures = true
                    },
                    DataType = "numeric",
                    FeatureColumns = features,
                    FileFormat = "csv",
                    MissingTokens = new List<string> { "", "NA", "NaN", "nan", "null", "?" },
                    Evaluation = new SimpleImputerJobSendRequestModel.SimpleImputerEvaluationModel
                    {
                        TestSize = 0.2,
                        RandomState = 42,
                        Shuffle = true
                    },
                    GenerateGraphs = false
                },
                Output = new ParallelModelImputeOutputModel
                {
                    Name = "preprocessing-smoke-impute.zip",
                    Description = "One SimpleImputer run",
                    RecordType = "Generic",
                    AccessTier = "Hot",
                    Tags = new List<string> { "preprocessing", "smoke-test" }
                },
                RequestTimeoutSeconds = 300
            };
            Save(Next("impute-request"), imputeRequest);
            await WaitToSendAsync(token);
            var imputeSent = await client.ImputeClient.SendAsync(
                modelId, imputeRequest, size, key, key, ApiTimeout, token);
            Save(Next("impute-send"), imputeSent);
            Assert.Equal("published", imputeSent.Status);
            await PollAsync("impute", async () =>
            {
                var response = await client.ImputeClient.StatusAsync(
                    modelId, imputeSent.JobId, size, ApiTimeout, token);
                Save(Next("impute-status"), response);
                if (response is ParallelModelImputeStatusResponseModel.Error error)
                    Assert.Fail($"Impute status error: {error.Detail}");
                return Assert.IsType<ParallelModelImputeStatusResponseModel.Success>(response).Status;
            }, Next, token);
            var imputeResult = await RetryAsync("impute-result", () =>
                client.ImputeClient.ResultAsync(
                    modelId: modelId,
                    jobId: imputeSent.JobId,
                    computeSize: size,
                    inputEncryptionKey: key,
                    timeout: ApiTimeout,
                    cancellationToken: token), Next, token);
            string imputedPath = ArtifactPaths(imputeResult).FirstOrDefault(p =>
                string.Equals(Path.GetFileName(p.Replace('\\', '/')), "imputed.csv", StringComparison.OrdinalIgnoreCase))
                ?? throw new JsonException("SimpleImputer result has no imputed.csv");
            var imputeExtract = await RetryAsync("imputed-extract", () =>
                client.ImputeClient.ExtractAsync(
                    modelId: modelId,
                    jobId: imputeSent.JobId,
                    fileName: imputedPath,
                    computeSize: size,
                    inputEncryptionKey: key,
                    outputEncryptionKey: key,
                    timeout: ApiTimeout,
                    cancellationToken: token), Next, token);
            Assert.NotEqual(Guid.Empty, imputeExtract.UploadedBlobId);
            byte[] imputedBytes = await RetryAsync("imputed-download", () =>
                client.ImputeClient.DownloadBytesAsync(modelId, imputeSent.JobId,
                    imputeExtract.UploadedBlobId, size, key, ApiTimeout, token), Next, token);
            SaveFile(Next("imputed-download"), "imputed.csv", imputedBytes);
            var imputed = InspectImputedCsv(imputedBytes, imputeExtract.UploadedBlobId, imputeSent.JobId);

            // Impute removes the target column. The target-dependent operations reuse
            // the SAME train.csv upload; no extra Dataset, Split, or Impute jobs.
            var labelledTrain = new PreprocessingInput(
                trainExtract.UploadedBlobId, selectionSent.JobId, "TrainTestSplit", trainPath,
                "csv", features, Array.Empty<string>(), features,
                new[] { target }, target, classes, trainRows.Count - 1, Profile);

            var failures = new System.Collections.Concurrent.ConcurrentBag<string>();
            var successes = new System.Collections.Concurrent.ConcurrentBag<string>();
            await Task.WhenAll(Algorithms.Select(async algorithm =>
            {
                // OneHotEncoder uses the discrete target as a feature to exercise the endpoint;
                // label_binarize treats it as the target. Other five use imputed.csv.
                PreprocessingInput input = algorithm switch
                {
                    "label_binarize" => labelledTrain,
                    "OneHotEncoder" => labelledTrain with { TargetColumn = null },
                    _ => imputed
                };
                int serial = 0;
                string Step(string stage) => $"Preprocessing-Small-{algorithm}-{++serial:000}-{stage}";
                try
                {
                    await RunPreprocessingAsync(algorithm, input, client, modelId, size, key, Step, token);
                    successes.Add(algorithm);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    TestResponseWriterHelper.SaveException(Category, Step("error"), ex, source: "live-api");
                    failures.Add($"{algorithm}: {ex.Message}");
                }
            }));
            Save(Next("summary"), new
            {
                dataset_jobs = 1,
                model_selection_jobs = 1,
                impute_jobs = 1,
                preprocessing_jobs_expected = Algorithms.Length,
                preprocessing_succeeded = successes.OrderBy(x => x).ToArray(),
                preprocessing_failed = failures.OrderBy(x => x).ToArray(),
                imputed_blob_id = imputeExtract.UploadedBlobId,
                train_blob_id = trainExtract.UploadedBlobId,
                note = "label_binarize and OneHotEncoder use train.csv because imputed.csv has no target"
            });
            Assert.True(failures.IsEmpty, "Preprocessing failures: " + string.Join(" | ", failures));
            Assert.Equal(Algorithms.Length, successes.Count);
        }

        private static PreprocessingInput InspectImputedCsv(byte[] bytes, Guid blobId, Guid jobId)
        {
            var rows = ParseDelimitedRecords(bytes, ',');
            Assert.True(rows.Count >= 3, "imputed.csv must have a header and two data rows");
            var headers = rows[0];
            var data = rows.Skip(1).ToArray();
            var numeric = new List<string>();
            var nonnegative = new List<string>();
            var varying = new List<string>();
            foreach (string column in headers)
            {
                if (column is "partition" or "row_index")
                    continue;
                int index = headers.IndexOf(column);
                double[] values = data.Select(row =>
                    double.Parse(row[index], CultureInfo.InvariantCulture)).ToArray();
                Assert.All(values, v => Assert.True(double.IsFinite(v), $"{column} has non-finite values"));
                numeric.Add(column);
                if (values.All(v => v >= 0))
                    nonnegative.Add(column);
                if (values.Distinct().Count() > 1)
                    varying.Add(column);
            }
            Assert.NotEmpty(numeric);
            // The observed imputed.csv contains a nonnegative row_index. Use it only
            // as a fallback for FunctionTransformer log1p; not for scaling/normalizing.
            if (nonnegative.Count == 0 && headers.Contains("row_index"))
                nonnegative.Add("row_index");
            return new PreprocessingInput(blobId, jobId, "SimpleImputer", "imputed.csv",
                "csv", numeric, nonnegative, varying, Array.Empty<string>(), null,
                Array.Empty<int>(), data.Length, Profile);
        }

        private static async Task RunPreprocessingAsync(
            string algorithm, PreprocessingInput input, ParallelModelClient client,
            Guid modelId, string size, string key, Func<string, string> next, CancellationToken token)
        {
            Save(next("input"), new
            {
                algorithm,
                input_file = input.ArtifactPath,
                input_blob_id = input.BlobId,
                columns = input.NumericColumns,
                target = input.TargetColumn
            });
            await WaitToSendAsync(token);
            var sent = await SendPreprocessingAsync(
                algorithm, client, modelId, input, size, key, next("request"), token);
            Save(next("send"), sent);
            Assert.Equal("published", sent.Status);
            await PollAsync(algorithm, async () =>
            {
                var response = await client.PreprocessingClient.StatusAsync(
                    modelId, sent.JobId, size, ApiTimeout, token);
                Save(next("status"), response);
                if (response is ParallelModelPreprocessingStatusResponseModel.Error error)
                    Assert.Fail($"{algorithm} returned error: {error.Detail}");
                return Assert.IsType<ParallelModelPreprocessingStatusResponseModel.Success>(response).Status;
            }, next, token);
            var result = await RetryAsync($"{algorithm}-result", () =>
                client.PreprocessingClient.ResultAsync(
                    modelId: modelId,
                    jobId: sent.JobId,
                    computeSize: size,
                    inputEncryptionKey: key,
                    timeout: ApiTimeout,
                    cancellationToken: token), next, token);
            // Do not wait 2 minutes for Log Analytics. Single best-effort log request.
            try
            {
                var logs = await client.PreprocessingClient.LogAsync(
                    modelId, sent.JobId, size, TimeSpan.FromSeconds(10), token);
                Save(next("log"), logs);
            }
            catch (ParallelModelApiException ex) { SaveError(next("log-unavailable"), ex); }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                Save(next("log-unavailable"), new
                {
                    error = ex.Message
                });
            }

            // A smoke test needs only the primary transformed CSV, not all result files.
            string? transformedPath = ArtifactPaths(result).FirstOrDefault(p =>
                string.Equals(Path.GetFileName(p.Replace('\\', '/')), "transformed.csv", StringComparison.OrdinalIgnoreCase));
            if (transformedPath is null)
                throw new JsonException($"{algorithm} result has no transformed.csv");
            var extracted = await RetryAsync($"{algorithm}-extract", () =>
                client.PreprocessingClient.ExtractAsync(
                    modelId: modelId,
                    jobId: sent.JobId,
                    fileName: transformedPath,
                    computeSize: size,
                    inputEncryptionKey: key,
                    outputEncryptionKey: key,
                    timeout: ApiTimeout,
                    cancellationToken: token), next, token);
            Assert.NotEqual(Guid.Empty, extracted.UploadedBlobId);
            byte[] output = await RetryAsync($"{algorithm}-download", () =>
                client.PreprocessingClient.DownloadBytesAsync(
                    modelId: modelId,
                    jobId: sent.JobId,
                    blobId: extracted.UploadedBlobId,
                    computeSize: size,
                    inputEncryptionKey: key,
                    timeout: ApiTimeout,
                    cancellationToken: token), next, token);
            SaveFile(next("download"), $"{algorithm}-transformed.csv", output);
            Save(next("completed"), new
            {
                algorithm,
                job_id = sent.JobId,
                input_blob_id = input.BlobId,
                output_blob_id = extracted.UploadedBlobId,
                downloaded_bytes = output.Length
            });
        }

        private static async Task PollAsync(
            string stage, Func<Task<string>> getStatus,
            Func<string, string> next, CancellationToken token)
        {
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(4);
            for (; ; )
            {
                try
                {
                    string status = await getStatus();
                    if (IsSuccess(status))
                        return;
                    if (IsFailed(status))
                        Assert.Fail($"{stage} job failed with '{status}'");
                }
                catch (ParallelModelApiException ex)
                {
                    SaveError(next("status-error"), ex);
                    if (!IsTransient(ex))
                        throw;
                }
                if (DateTimeOffset.UtcNow >= deadline)
                    throw new TimeoutException($"Timed out waiting for {stage} status");
                await Task.Delay(PollInterval, token);
            }
        }

        private static async Task<T> RetryAsync<T>(
            string stage, Func<Task<T>> call,
            Func<string, string> next, CancellationToken token)
        {
            // Retry transient missing result / artifact without the old 5-minute waits.
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(2);
            for (; ; )
            {
                try
                {
                    T response = await call();
                    if (response is byte[] bytes)
                        Save(next(stage + "-manifest"), new
                        {
                            size_bytes = bytes.Length
                        });
                    else
                        Save(next(stage), response!);
                    return response;
                }
                catch (ParallelModelApiException ex)
                {
                    SaveError(next($"{stage}-error"), ex);
                    if (!IsTransient(ex))
                        throw;
                }
                if (DateTimeOffset.UtcNow >= deadline)
                    throw new TimeoutException($"Timed out waiting for {stage}");
                await Task.Delay(PollInterval, token);
            }
        }

        private static List<string> ArtifactPaths(object result)
        {
            using JsonDocument json = JsonDocument.Parse(JsonSerializer.Serialize(result));
            return EnumeratePaths(json.RootElement).Distinct(StringComparer.Ordinal).ToList();
        }

        private static IEnumerable<string> EnumeratePaths(JsonElement element)
        {
            if (element.ValueKind != JsonValueKind.Object)
                yield break;
            if (element.TryGetProperty("artifact_files", out var files) &&
                files.ValueKind == JsonValueKind.Array)
                foreach (var value in files.EnumerateArray())
                    if (value.ValueKind == JsonValueKind.String &&
                        !string.IsNullOrWhiteSpace(value.GetString()))
                        yield return value.GetString()!;
            foreach (var property in element.EnumerateObject())
                if (property.Value.ValueKind == JsonValueKind.Object)
                    foreach (string nested in EnumeratePaths(property.Value))
                        yield return nested;
        }

        private static void Save(string name, object response) =>
            TestResponseWriterHelper.Save(Category, name, response);

        private static void SaveError(string name, ParallelModelApiException ex) =>
            Save(name, new
            {
                status_code = (int)ex.StatusCode,
                ex.ErrorCode,
                ex.Detail,
                ex.TraceId,
                ex.RequestId,
                ex.ValidationErrors,
                ex.RetryAfter
            });

        private static void SaveFile(string name, string filename, byte[] bytes)
        {
            Assert.NotEmpty(bytes);
            string directory = Path.Combine(TestResponseWriterHelper.GetOutputDirectory(Category), "artifacts");
            Directory.CreateDirectory(directory);
            string safe = new string(filename.Select(c =>
                char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_').ToArray());
            File.WriteAllBytes(Path.Combine(directory, name + "-" + safe), bytes);
            Save(name + "-manifest", new
            {
                file = safe,
                bytes = bytes.Length
            });
        }

        private static bool IsSuccess(string? status) =>
            status is not null && (status.Equals("success", StringComparison.OrdinalIgnoreCase) ||
            status.Equals("succeeded", StringComparison.OrdinalIgnoreCase) ||
            status.Equals("completed", StringComparison.OrdinalIgnoreCase));

        private static bool IsFailed(string? status) =>
            status is not null && (status.Equals("error", StringComparison.OrdinalIgnoreCase) ||
            status.Equals("failed", StringComparison.OrdinalIgnoreCase) ||
            status.Equals("cancelled", StringComparison.OrdinalIgnoreCase) ||
            status.Equals("deadletter", StringComparison.OrdinalIgnoreCase));

        private static bool IsTransient(ParallelModelApiException ex) =>
            (int)ex.StatusCode is 404 or 408 or 409 or 429 or >= 500;

        private static async Task WaitToSendAsync(CancellationToken token)
        {
            await SendGate.WaitAsync(token);
            try
            {
                TimeSpan wait = _lastSent + MinimumSendInterval - DateTimeOffset.UtcNow;
                if (wait > TimeSpan.Zero)
                    await Task.Delay(wait, token);
                _lastSent = DateTimeOffset.UtcNow;
            }
            finally { SendGate.Release(); }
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

        private static ParallelModelPreprocessingOutputModel CreatePreprocessingOutput(
            string algorithm, string imputeArtifact) => new()
            {
                Name = $"preprocessing-{algorithm}-{Path.GetFileNameWithoutExtension(imputeArtifact)}.zip",
                Description = $"Preprocessing {algorithm} on Impute artifact {imputeArtifact}",
                RecordType = "Generic",
                AccessTier = "Hot",
                Tags = new List<string> { "preprocessing", "impute", "integration-tests", algorithm }
            };

        private static async Task<ParallelModelPreprocessingSendResponseModel> SendPreprocessingAsync(
            string algorithm, ParallelModelClient client, Guid modelId,
            PreprocessingInput input, string computeSize, string encryptionKey,
            string requestLogName, CancellationToken token)
        {
            List<string> numeric = input.NumericColumns.ToList();
            // Preserve actual observed numeric column names; never pass filenames or guess columns.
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
    }
}