using Microsoft.VisualBasic.FileIO;
using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Blob;
using ParallelModel.Sdk.Blob.Models;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.ML.FeatureSelection.Models;
using ParallelModel.Sdk.ML.FeatureSelection.Models.Requests;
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

namespace ParallelModel.Sdk.UnitTests;

public sealed class TrainingReady_IntegrationTests
{
    private const string Category = TestResponseWriterHelper.TrainingReady;
    private const int SelectedFeatureCount = 5;
    private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan SendSpacing = TimeSpan.FromSeconds(12);
    private static readonly SemaphoreSlim SendGate = new(1, 1);
    private static DateTimeOffset _previousSend = DateTimeOffset.MinValue;

    private sealed record Artifact(Guid JobId, Guid BlobId, string Path, byte[] Bytes);
    private sealed record Partition(string Name, Artifact Split, Artifact Prepared,
        string[] Features, string Target, int Rows);
    private sealed record CsvTable(string[] Headers, List<string[]> Rows);

    private sealed class RunLog
    {
        private int _number;
        private readonly string _prefix = $"TR-{DateTimeOffset.UtcNow:MMddHHmm}-{Guid.NewGuid().ToString("N")[..8]}";

        public string Next(string stage) => $"{_prefix}-{Interlocked.Increment(ref _number):000}-{stage}";

        public void Save(string stage, object payload) =>
            TestResponseWriterHelper.Save(Category, Next(stage), payload, source: "live-workflow");

        public void Error(string stage, Exception error) =>
            TestResponseWriterHelper.SaveException(Category, Next(stage), error, source: "live-api");

        public string SaveCsv(string stage, byte[] bytes)
        {
            Assert.NotEmpty(bytes);
            string dir = Path.Combine(TestResponseWriterHelper.GetOutputDirectory(Category), "artifacts");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, Next(stage) + ".csv");
            File.WriteAllBytes(path, bytes);
            Save(stage + "-saved-file", new
            {
                path,
                size_bytes = bytes.Length
            });
            return path;
        }
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task DatasetToTrainingReady_TrainAndTestParallel_NoTraining()
    {
        TestEnvironmentHelper.LoadEnvIfAvailable();
        CancellationToken token = TestContext.Current.CancellationToken;
        Guid modelId = TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
        string size = TestEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
        string key = TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");
        RunLog log = new();

        ParallelModelClient client = new(new DefaultParallelModelAuthenticationOptions
        {
            Region = TestEnvironmentHelper.Required("PARALLELMODEL_REGION"),
            ClientId = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
            ClientSecret = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
            Timeout = ApiTimeout,
            AutoRefreshToken = true,
            RefreshBeforeExpiry = TimeSpan.FromMinutes(2),
            RetryOnUnauthorized = true,
            MaxRetries = 3
        });
        ParallelModelBlobClient blobs = new(client);

        try
        {
            // STEP 01: A small, local, entirely numeric, labelled classification dataset.
            var datasetRequest = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
            {
                Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                {
                    AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadWine,
                    PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                    AlgorithmParams = new ScikitLearnDatasetAlgorithmParams(),
                    AllowNetwork = false
                },
                Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                {
                    Name = "training-ready-wine-dataset.zip",
                    Description = "Dataset through pre-training integration workflow",
                    RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                    AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                    Tags = ["training-ready", "classification", "integration-test"]
                },
                RequestTimeoutSeconds = 300
            };
            log.Save("01-dataset-request", datasetRequest);
            await WaitToSendAsync(token);
            ParallelModelDatasetSendResponseModel<ScikitLearnDatasetAlgorithmParams> datasetSend =
                await client.DatasetClient.SendAsync(modelId, datasetRequest, size, key, ApiTimeout, token);
            log.Save("01-dataset-send", datasetSend);
            Assert.Equal("published", datasetSend.Status);
            Assert.NotEqual(Guid.Empty, datasetSend.JobId);
            await PollAsync("dataset", async () =>
            {
                var response = await client.DatasetClient.StatusAsync(modelId, datasetSend.JobId,
                    size, ApiTimeout, token);
                log.Save("01-dataset-status", response);
                return Assert.IsType<ParallelModelDatasetStatusResponseModel.Success>(response).Status;
            }, token);
            await TryReadLogAsync("01-dataset", log, async () => (object)await
                client.DatasetClient.LogAsync(modelId, datasetSend.JobId, size,
                    TimeSpan.FromSeconds(12), token), token);
            ParallelModelDatasetResultResponseModel datasetResult = await RetryAsync(
                "01-dataset-result", log, () => client.DatasetClient.ResultAsync(
                    modelId, datasetSend.JobId, size, key, ApiTimeout, token), token);
            string[] features = datasetResult.Stats?.FeatureColumns?.ToArray()
                ?? throw new JsonException("Dataset result is missing stats.feature_columns.");
            string target = datasetResult.Stats?.TargetColumns?.Single()
                ?? throw new JsonException("Dataset result needs exactly one target column.");
            Assert.NotEmpty(features);
            Assert.DoesNotContain(target, features);
            Artifact datasetCsv = await ExtractDatasetAsync(client, modelId, size, key,
                datasetSend.JobId, RequireArtifact(datasetResult.ArtifactFiles, "dataset.csv"), log, token);
            RequireCsv(datasetCsv.Bytes, features, target, minRows: 30);
            log.Save("01-handoff-to-split", new
            {
                datasetCsv.JobId,
                datasetCsv.BlobId,
                datasetCsv.Path,
                features,
                target
            });

            // STEP 02: One split; BOTH train.csv and test.csv are required downstream.
            var splitRequest = new TrainTestSplitJobSendRequestModel
            {
                Input = new TrainTestSplitJobSendRequestModel.TrainTestSplitInputModel
                {
                    InputBlobId = datasetCsv.BlobId,
                    AlgorithmType = "train_test_split",
                    FeatureColumns = features.ToList(),
                    FileFormat = "csv",
                    TargetColumn = target,
                    AlgorithmParams = new TrainTestSplitJobSendRequestModel.TrainTestSplitAlgorithmParamsModel
                    {
                        TestSize = 0.25,
                        RandomState = 42,
                        Shuffle = true,
                        Stratify = true
                    },
                    Evaluation = new TrainTestSplitJobSendRequestModel.TrainTestSplitInputEvaluationModel
                    {
                        TestSize = 0.25,
                        RandomState = 42,
                        Shuffle = true,
                        Stratify = true
                    },
                    GenerateGraphs = false
                },
                Output = new ParallelModelModelSelectionOutputModel
                {
                    Name = "training-ready-wine-split.zip",
                    Description = "Stratified train/test split",
                    RecordType = "Generic",
                    AccessTier = "Hot",
                    Tags = ["training-ready", "split"]
                },
                RequestTimeoutSeconds = 300
            };
            log.Save("02-split-request", splitRequest);
            await WaitToSendAsync(token);
            ParallelModelModelSelectionSendResponseModel splitSend = await
                client.ModelSelectionClient.SendAsync(modelId, splitRequest, size, key, key, ApiTimeout, token);
            log.Save("02-split-send", splitSend);
            Assert.Equal("published", splitSend.Status);
            Assert.NotEqual(Guid.Empty, splitSend.JobId);
            await PollAsync("model-selection", async () =>
            {
                var response = await client.ModelSelectionClient.StatusAsync(modelId, splitSend.JobId,
                    size, ApiTimeout, token);
                log.Save("02-split-status", response);
                return Assert.IsType<ParallelModelModelSelectionStatusResponseModel.Success>(response).Status;
            }, token);
            await TryReadLogAsync("02-split", log, async () => (object)await
                client.ModelSelectionClient.LogAsync(modelId, splitSend.JobId, size,
                    TimeSpan.FromSeconds(12), token), token);
            ParallelModelModelSelectionResultResponseModel splitResult = await RetryAsync(
                "02-split-result", log, () => client.ModelSelectionClient.ResultAsync(
                    modelId: modelId,
                    jobId: splitSend.JobId,
                    computeSize: size,
                    inputEncryptionKey: key,
                    timeout: ApiTimeout,
                    cancellationToken: token), token);
            // The extraction endpoints may share a container/artifact service: serialize these
            // two extractions to avoid redundant extraction races, then process in parallel.
            Artifact trainCsv = await ExtractSplitAsync(client, modelId, size, key,
                splitSend.JobId, RequireArtifact(splitResult.ArtifactFiles, "train.csv"), log, token);
            Artifact testCsv = await ExtractSplitAsync(client, modelId, size, key,
                splitSend.JobId, RequireArtifact(splitResult.ArtifactFiles, "test.csv"), log, token);
            RequireCsv(trainCsv.Bytes, features, target, minRows: 10);
            RequireCsv(testCsv.Bytes, features, target, minRows: 10);
            log.Save("02-handoff-to-parallel-branches", new
            {
                train_blob_id = trainCsv.BlobId,
                test_blob_id = testCsv.BlobId,
                train_rows = ParseCsv(trainCsv.Bytes).Rows.Count,
                test_rows = ParseCsv(testCsv.Bytes).Rows.Count
            });

            // STEPS 03/04: The two branches now run concurrently. Each branch executes
            // SimpleImputer -> normalize, recording all four phases for EACH job.
            Task<Partition> trainTask = PrepareBranchAsync("train", trainCsv, features, target,
                client, blobs, modelId, size, key, log, token);
            Task<Partition> testTask = PrepareBranchAsync("test", testCsv, features, target,
                client, blobs, modelId, size, key, log, token);
            await Task.WhenAll(trainTask, testTask);
            Partition train = await trainTask;
            Partition test = await testTask;

            // STEP 05: Feature selection FITS ON TRAIN ONLY. Do not score/select features
            // using test labels; the selected names are reused unchanged on test.
            string requestJson = JsonSerializer.Serialize(new
            {
                input = new
                {
                    input_blob_id = train.Prepared.BlobId,
                    file_format = "csv",
                    data_type = "numeric_table",
                    feature_columns = features,
                    algorithm_type = "SelectKBest",
                    algorithm_params = new
                    {
                        score_func = "f_classif",
                        k = SelectedFeatureCount
                    },
                    evaluation = new
                    {
                        test_size = 0.2,
                        random_state = 42,
                        shuffle = true,
                        stratify = false
                    },
                    generate_graphs = false,
                    target_column = target
                },
                output = new
                {
                    name = "training-ready-select-k-best.zip",
                    description = "SelectKBest fit on train only",
                    record_type = "Generic",
                    access_tier = "Hot",
                    tags = new[] { "training-ready", "feature-selection" }
                },
                request_timeout_seconds = 300
            });
            SelectKBestJobSendRequestModel selectionRequest =
                JsonSerializer.Deserialize<SelectKBestJobSendRequestModel>(requestJson)
                ?? throw new JsonException("Unable to deserialize SelectKBest request.");
            log.Save("05-feature-selection-request", selectionRequest);
            await WaitToSendAsync(token);
            ParallelModelFeatureSelectionSendResponseModel selectionSend = await
                client.FeatureSelectionClient.SendAsync(modelId, selectionRequest,
                    size, key, key, ApiTimeout, token);
            log.Save("05-feature-selection-send", selectionSend);
            Assert.Equal("published", selectionSend.Status);
            Assert.NotEqual(Guid.Empty, selectionSend.JobId);
            await PollAsync("feature-selection", async () =>
            {
                var response = await client.FeatureSelectionClient.StatusAsync(modelId,
                    selectionSend.JobId, size, ApiTimeout, token);
                log.Save("05-feature-selection-status", response);
                if (response is ParallelModelFeatureSelectionStatusResponseModel.Error error)
                    Assert.Fail("Feature selection: " + error.Detail);
                return Assert.IsType<ParallelModelFeatureSelectionStatusResponseModel.Success>(response).Status;
            }, token);
            await TryReadLogAsync("05-feature-selection", log, async () => (object)await
                client.FeatureSelectionClient.LogAsync(modelId, selectionSend.JobId, size,
                    TimeSpan.FromSeconds(12), token), token);
            ParallelModelFeatureSelectionResultResponseModel selectionResult = await RetryAsync(
                "05-feature-selection-result", log, () =>
                    client.FeatureSelectionClient.ResultAsync(
                        modelId: modelId,
                        jobId: selectionSend.JobId,
                        computeSize: size,
                        inputEncryptionKey: key,
                        timeout: ApiTimeout,
                        cancellationToken: token), token);

            // Do not pretend that the output is a transformed CSV: the existing
            // FeatureSelection tests demonstrate feature_scores.csv, not a guaranteed
            // selected-data file. Inspect real metadata/artifacts before projecting.
            IReadOnlyList<string> selectionPaths = ArtifactPaths(selectionResult);
            var selectionFiles = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in new[] { "result.json", "feature_scores.csv", "selected.csv" })
            {
                string? path = selectionPaths.FirstOrDefault(p =>
                    Path.GetFileName(p.Replace('\\', '/')).Equals(name, StringComparison.OrdinalIgnoreCase));
                if (path is null)
                    continue;
                var extract = await RetryAsync("05-feature-selection-extract", log,
                    () => client.FeatureSelectionClient.ExtractAsync(
                        modelId: modelId, jobId: selectionSend.JobId,
                        fileName: path, computeSize: size, inputEncryptionKey: key, outputEncryptionKey: key, timeout: ApiTimeout, cancellationToken: token), token);
                Assert.NotEqual(Guid.Empty, extract.UploadedBlobId);
                byte[] bytes = await RetryBytesAsync("05-feature-selection-download", log,
                    () => client.FeatureSelectionClient.DownloadBytesAsync(modelId,
                        selectionSend.JobId, extract.UploadedBlobId, computeSize: size, inputEncryptionKey: key, timeout: ApiTimeout, cancellationToken: token), token);
                selectionFiles[name] = bytes;
                log.Save("05-feature-selection-artifact", new
                {
                    path,
                    extract.UploadedBlobId,
                    downloaded_bytes = bytes.Length
                });
                if (name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                    log.SaveCsv("05-feature-selection-" + name, bytes);
            }
            string[] selected = ResolveSelectedFeatures(selectionResult, selectionFiles,
                features, SelectedFeatureCount);
            log.Save("05-selected-training-features", new
            {
                job_id = selectionSend.JobId,
                selected_features = selected,
                train_blob_id = train.Prepared.BlobId,
                source_artifacts = selectionPaths
            });

            // STEP 06: Select exactly the same feature columns for both partitions.
            // Only these two final CSVs are uploaded; no ML training job is submitted.
            Task<Artifact> trainReadyTask = ProjectAndUploadAsync("train", train,
                selected, blobs, modelId, key, log, token);
            Task<Artifact> testReadyTask = ProjectAndUploadAsync("test", test,
                selected, blobs, modelId, key, log, token);
            await Task.WhenAll(trainReadyTask, testReadyTask);
            Artifact finalTrain = await trainReadyTask;
            Artifact finalTest = await testReadyTask;

            // Confirm that both final IDs are readable through the SDK, not just
            // that UploadAsync returned success.
            Task<byte[]> checkTrain = blobs.DownloadBytesAsync(modelId, finalTrain.BlobId, key);
            Task<byte[]> checkTest = blobs.DownloadBytesAsync(modelId, finalTest.BlobId, key);
            await Task.WhenAll(checkTrain, checkTest);
            Assert.Equal(finalTrain.Bytes, await checkTrain);
            Assert.Equal(finalTest.Bytes, await checkTest);
            log.Save("06-final-blob-readback-verified", new
            {
                train_blob_id = finalTrain.BlobId,
                test_blob_id = finalTest.BlobId,
                train_bytes = finalTrain.Bytes.Length,
                test_bytes = finalTest.Bytes.Length,
                match = true
            });

            log.Save("99-TRAINING-READY-summary", new
            {
                training_implemented = false,
                next_step = "Training (e.g., LogisticRegression / RandomForestClassifier)",
                dataset_job_id = datasetSend.JobId,
                split_job_id = splitSend.JobId,
                selection_job_id = selectionSend.JobId,
                train_blob_id = finalTrain.BlobId,
                test_blob_id = finalTest.BlobId,
                target_column = target,
                feature_columns = selected,
                file_format = "csv",
                train_rows = train.Rows,
                test_rows = test.Rows,
                train_source = "load_wine -> train.csv -> imputed.csv -> transformed.csv -> SelectKBest columns",
                test_source = "load_wine -> test.csv -> imputed.csv -> transformed.csv -> same train-selected columns",
                note = "Feature extraction omitted because load_wine contains numeric features. " +
                       "Test labels were not used for feature selection. " +
                       "Feature projection is local, not an SDK job."
            });
            Assert.NotEqual(Guid.Empty, finalTrain.BlobId);
            Assert.NotEqual(Guid.Empty, finalTest.BlobId);
            Assert.NotEqual(finalTrain.BlobId, finalTest.BlobId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.Error("FAILED-workflow", ex);
            throw;
        }
    }

    private static async Task<Partition> PrepareBranchAsync(
        string branch, Artifact split, string[] features, string target,
        ParallelModelClient client, ParallelModelBlobClient blobs,
        Guid modelId, string size, string key, RunLog log, CancellationToken token)
    {
        // STEP 03: numeric imputation. Input is the exact extracted split blob ID.
        var request = new SimpleImputerJobSendRequestModel
        {
            Input = new SimpleImputerJobSendRequestModel.SimpleImputerInputModel
            {
                InputBlobId = split.BlobId,
                ClassifierType = "SimpleImputer",
                ClassifierParams = new SimpleImputerJobSendRequestModel.SimpleImputerClassifierParamsModel
                {
                    Strategy = "mean",
                    AddIndicator = false,
                    KeepEmptyFeatures = true
                },
                DataType = "numeric",
                FeatureColumns = features.ToList(),
                FileFormat = "csv",
                MissingTokens = ["", "NA", "NaN", "nan", "null", "?"],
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
                Name = $"training-ready-{branch}-impute.zip",
                Description = $"SimpleImputer on {branch}.csv",
                RecordType = "Generic",
                AccessTier = "Hot",
                Tags = ["training-ready", branch, "impute"]
            },
            RequestTimeoutSeconds = 300
        };
        log.Save($"03-{branch}-impute-request", request);
        await WaitToSendAsync(token);
        ParallelModelImputeSendResponseModel sent = await client.ImputeClient.SendAsync(
            modelId, request, size, key, key, ApiTimeout, token);
        log.Save($"03-{branch}-impute-send", sent);
        Assert.Equal("published", sent.Status);
        Assert.NotEqual(Guid.Empty, sent.JobId);
        await PollAsync(branch + " impute", async () =>
        {
            var response = await client.ImputeClient.StatusAsync(modelId, sent.JobId,
                size, ApiTimeout, token);
            log.Save($"03-{branch}-impute-status", response);
            if (response is ParallelModelImputeStatusResponseModel.Error error)
                Assert.Fail(branch + " impute: " + error.Detail);
            return Assert.IsType<ParallelModelImputeStatusResponseModel.Success>(response).Status;
        }, token);
        await TryReadLogAsync($"03-{branch}-impute", log, async () => (object)await
            client.ImputeClient.LogAsync(modelId, sent.JobId, size,
                TimeSpan.FromSeconds(12), token), token);
        ParallelModelImputeResultResponseModel result = await RetryAsync(
            $"03-{branch}-impute-result", log, () => client.ImputeClient.ResultAsync(
                modelId: modelId, jobId: sent.JobId, computeSize: size, inputEncryptionKey: key, timeout: ApiTimeout, cancellationToken: token), token);
        string imputedPath = RequireArtifact(ArtifactPaths(result), "imputed.csv");
        var imputedExtract = await RetryAsync($"03-{branch}-impute-extract", log,
            () => client.ImputeClient.ExtractAsync(modelId: modelId, jobId: sent.JobId,
                fileName: imputedPath, computeSize: size, inputEncryptionKey: key, outputEncryptionKey: key, timeout: ApiTimeout, cancellationToken: token), token);
        Assert.NotEqual(Guid.Empty, imputedExtract.UploadedBlobId);
        byte[] imputedBytes = await RetryBytesAsync($"03-{branch}-impute-download", log,
            () => client.ImputeClient.DownloadBytesAsync(modelId: modelId, jobId: sent.JobId,
                blobId: imputedExtract.UploadedBlobId, computeSize: size, inputEncryptionKey: key, timeout: ApiTimeout, cancellationToken: token), token);
        log.SaveCsv($"03-{branch}-imputed", imputedBytes);
        log.Save($"03-{branch}-impute-handoff", new
        {
            input_blob_id = split.BlobId,
            output_blob_id = imputedExtract.UploadedBlobId,
            imputedPath,
            sent.JobId
        });

        // SimpleImputer removes labels in the supplied test fixture. Verify all
        // imputed feature rows against the split source (no missing values in Wine),
        // then explicitly restore the ORIGINAL labels before preprocessing.
        byte[] labelled = RestoreTargetWithVerifiedRowMatch(
            split.Bytes, imputedBytes, features, target);
        string labelledPath = log.SaveCsv($"03-{branch}-labelled-imputed", labelled);
        Guid labelledBlobId = await UploadCsvAsync(blobs, modelId, key,
            labelledPath, $"training-ready-{branch}-labelled-imputed.csv", log, token);
        log.Save($"03-{branch}-impute-to-preprocessing", new
        {
            impute_extracted_blob_id = imputedExtract.UploadedBlobId,
            next_input_blob_id = labelledBlobId,
            explanation = "Restored labels after verifying each imputed row against its original split row."
        });

        // STEP 04: row-wise normalize (stateless, so independent train/test is safe).
        // KeepOtherColumns=true is essential to preserve the original target.
        var normalize = new NormalizeJobSendRequestModel
        {
            Input = new NormalizeJobSendRequestModel.NormalizeInputModel
            {
                InputBlobId = labelledBlobId,
                PreprocessorType = "normalize",
                PreprocessorParams = new NormalizeJobSendRequestModel.NormalizeParams
                {
                    ReturnNorm = false
                },
                FeatureColumns = features.ToList(),
                FileFormat = "csv",
                TargetColumn = target,
                KeepOtherColumns = true,
                GenerateGraphs = false
            },
            Output = new ParallelModelPreprocessingOutputModel
            {
                Name = $"training-ready-{branch}-normalized.zip",
                Description = $"Normalize {branch} rows for training",
                RecordType = "Generic",
                AccessTier = "Hot",
                Tags = ["training-ready", branch, "normalize"]
            },
            RequestTimeoutSeconds = 300
        };
        log.Save($"04-{branch}-normalize-request", normalize);
        await WaitToSendAsync(token);
        ParallelModelPreprocessingSendResponseModel normalizeSent = await
            client.PreprocessingClient.SendAsync(modelId, normalize, size, key, key, ApiTimeout, token);
        log.Save($"04-{branch}-normalize-send", normalizeSent);
        Assert.Equal("published", normalizeSent.Status);
        Assert.NotEqual(Guid.Empty, normalizeSent.JobId);
        await PollAsync(branch + " normalize", async () =>
        {
            var response = await client.PreprocessingClient.StatusAsync(modelId, normalizeSent.JobId,
                size, ApiTimeout, token);
            log.Save($"04-{branch}-normalize-status", response);
            if (response is ParallelModelPreprocessingStatusResponseModel.Error error)
                Assert.Fail(branch + " normalize: " + error.Detail);
            return Assert.IsType<ParallelModelPreprocessingStatusResponseModel.Success>(response).Status;
        }, token);
        await TryReadLogAsync($"04-{branch}-normalize", log, async () => (object)await
            client.PreprocessingClient.LogAsync(modelId, normalizeSent.JobId, size,
                TimeSpan.FromSeconds(12), token), token);
        ParallelModelPreprocessingResultResponseModel normalizeResult = await RetryAsync(
            $"04-{branch}-normalize-result", log, () => client.PreprocessingClient.ResultAsync(
                modelId: modelId, jobId: normalizeSent.JobId, computeSize: size, inputEncryptionKey: key, timeout: ApiTimeout, cancellationToken: token), token);
        string transformedPath = RequireArtifact(ArtifactPaths(normalizeResult), "transformed.csv");
        var transformedExtract = await RetryAsync($"04-{branch}-normalize-extract", log,
            () => client.PreprocessingClient.ExtractAsync(modelId: modelId, jobId: normalizeSent.JobId,
                fileName: transformedPath, computeSize: size, inputEncryptionKey: key, outputEncryptionKey: key, timeout: ApiTimeout, cancellationToken: token), token);
        Assert.NotEqual(Guid.Empty, transformedExtract.UploadedBlobId);
        byte[] transformedBytes = await RetryBytesAsync($"04-{branch}-normalize-download", log,
            () => client.PreprocessingClient.DownloadBytesAsync(modelId, normalizeSent.JobId,
                transformedExtract.UploadedBlobId, size, key, ApiTimeout, token), token);
        log.SaveCsv($"04-{branch}-normalized", transformedBytes);
        ValidateNormalizationInputOutput(labelled, transformedBytes, features, target);
        log.Save($"04-{branch}-normalize-handoff", new
        {
            input_blob_id = labelledBlobId,
            output_blob_id = transformedExtract.UploadedBlobId,
            transformedPath,
            feature_columns = features,
            target_column = target
        });
        return new Partition(branch, split,
            new Artifact(normalizeSent.JobId, transformedExtract.UploadedBlobId,
                transformedPath, transformedBytes), features, target,
            ParseCsv(transformedBytes).Rows.Count);
    }

    private static async Task<Artifact> ProjectAndUploadAsync(string branch, Partition partition,
        string[] selected, ParallelModelBlobClient blobs, Guid modelId, string key,
        RunLog log, CancellationToken token)
    {
        CsvTable source = ParseCsv(partition.Prepared.Bytes);
        RequireColumns(source, selected.Append(partition.Target).ToArray());
        string[] columns = [.. selected, partition.Target];
        int[] indices = columns.Select(c => Array.IndexOf(source.Headers, c)).ToArray();
        CsvTable projection = new(columns, source.Rows.Select(row =>
            indices.Select(i => row[i]).ToArray()).ToList());
        byte[] bytes = EncodeCsv(projection);
        string path = log.SaveCsv($"06-{branch}-training-ready", bytes);
        Guid blobId = await UploadCsvAsync(blobs, modelId, key, path,
            $"training-ready-{branch}.csv", log, token);
        log.Save($"06-{branch}-training-input", new
        {
            partition = branch,
            source_blob_id = partition.Prepared.BlobId,
            uploaded_blob_id = blobId,
            feature_columns = selected,
            target_column = partition.Target,
            rows = projection.Rows.Count,
            file_path = path
        });
        return new Artifact(partition.Prepared.JobId, blobId, path, bytes);
    }

    private static async Task<Artifact> ExtractDatasetAsync(ParallelModelClient client,
        Guid modelId, string size, string key, Guid jobId, string path,
        RunLog log, CancellationToken token)
    {
        var extract = await RetryAsync("01-dataset-extract", log, () =>
            client.DatasetClient.ExtractAsync(modelId, jobId, path, size, key, key,
                ApiTimeout, token), token);
        Assert.NotEqual(Guid.Empty, extract.UploadedBlobId);
        byte[] bytes = await RetryBytesAsync("01-dataset-download", log, () =>
            client.DatasetClient.DownloadBytesAsync(modelId, jobId, extract.UploadedBlobId,
                size, key, ApiTimeout, token), token);
        log.SaveCsv("01-dataset", bytes);
        return new Artifact(jobId, extract.UploadedBlobId, path, bytes);
    }

    private static async Task<Artifact> ExtractSplitAsync(ParallelModelClient client,
        Guid modelId, string size, string key, Guid jobId, string path,
        RunLog log, CancellationToken token)
    {
        var extract = await RetryAsync("02-split-extract", log, () =>
            client.ModelSelectionClient.ExtractAsync(
                modelId: modelId, jobId: jobId, fileName: path, computeSize: size, inputEncryptionKey: key, outputEncryptionKey: key, timeout: ApiTimeout, cancellationToken: token), token);
        Assert.NotEqual(Guid.Empty, extract.UploadedBlobId);
        byte[] bytes = await RetryBytesAsync("02-split-download", log, () =>
            client.ModelSelectionClient.DownloadBytesAsync(modelId: modelId, jobId: jobId, blobId: extract.UploadedBlobId, computeSize: size, inputEncryptionKey: key, timeout: ApiTimeout, cancellationToken: token), token);
        log.SaveCsv("02-split-" + Path.GetFileName(path), bytes);
        return new Artifact(jobId, extract.UploadedBlobId, path, bytes);
    }

    private static async Task<Guid> UploadCsvAsync(ParallelModelBlobClient blobs,
        Guid modelId, string key, string path, string name,
        RunLog log, CancellationToken token)
    {
        ParallelModelResponse response = await blobs.UploadAsync(modelId, path, key,
            name: name,
            description: "Output of pre-training live integration workflow",
            recordType: "Generic", accessTier: "Hot",
            tags: ["training-ready", "integration-test"],
            timeout: ApiTimeout, cancellationToken: token);
        ParallelModelResponse<ParallelModelBlobResponseModel> typed =
            response.AsTyped<ParallelModelBlobResponseModel>();
        log.Save("upload-response-" + name, typed);
        Assert.True(typed.Ok, "Blob upload failed: " + name);
        Guid blobId = typed.Data?.Id
            ?? throw new JsonException($"Blob upload for '{name}' returned no ID.");
        Assert.NotEqual(Guid.Empty, blobId);
        return blobId;
    }

    private static byte[] RestoreTargetWithVerifiedRowMatch(byte[] splitBytes,
        byte[] imputedBytes, string[] features, string target)
    {
        CsvTable original = ParseCsv(splitBytes);
        CsvTable imputed = ParseCsv(imputedBytes);
        RequireColumns(original, features.Append(target).ToArray());
        RequireColumns(imputed, features);
        Assert.Equal(original.Rows.Count, imputed.Rows.Count);
        int[] originalFeatures = features.Select(f => Array.IndexOf(original.Headers, f)).ToArray();
        int[] imputedFeatures = features.Select(f => Array.IndexOf(imputed.Headers, f)).ToArray();
        int targetIndex = Array.IndexOf(original.Headers, target);
        bool[] used = new bool[original.Rows.Count];
        var output = new List<string[]>(imputed.Rows.Count);
        foreach (string[] current in imputed.Rows)
        {
            List<int> matching = new();
            for (int i = 0; i < original.Rows.Count; i++)
            {
                if (used[i])
                    continue;
                if (originalFeatures.Select((col, k) =>
                    SameFiniteNumber(original.Rows[i][col], current[imputedFeatures[k]])).All(x => x))
                    matching.Add(i);
            }
            Assert.NotEmpty(matching); // no unmatched or invented imputed rows
            string label = original.Rows[matching[0]][targetIndex];
            Assert.All(matching, i => Assert.Equal(label, original.Rows[i][targetIndex]));
            int chosen = matching[0];
            used[chosen] = true;
            output.Add([.. imputedFeatures.Select(i => current[i]), label]);
        }
        Assert.All(used, matched => Assert.True(matched, "A source split row was lost."));
        return EncodeCsv(new CsvTable([.. features, target], output));
    }

    private static bool SameFiniteNumber(string left, string right)
    {
        if (!double.TryParse(left, NumberStyles.Float, CultureInfo.InvariantCulture, out double a) ||
            !double.TryParse(right, NumberStyles.Float, CultureInfo.InvariantCulture, out double b) ||
            !double.IsFinite(a) || !double.IsFinite(b))
            return false;
        return Math.Abs(a - b) <= 1e-8 * Math.Max(1.0, Math.Max(Math.Abs(a), Math.Abs(b)));
    }

    private static void ValidateNormalizationInputOutput(byte[] input,
        byte[] transformed, string[] features, string target)
    {
        CsvTable before = ParseCsv(input);
        CsvTable after = ParseCsv(transformed);
        RequireColumns(after, features.Append(target).ToArray());
        Assert.Equal(before.Rows.Count, after.Rows.Count);
        int inTarget = Array.IndexOf(before.Headers, target);
        int outTarget = Array.IndexOf(after.Headers, target);
        for (int i = 0; i < after.Rows.Count; i++)
        {
            Assert.True(SameFiniteNumber(before.Rows[i][inTarget], after.Rows[i][outTarget]),
                $"Target changed during normalization at row {i}.");
            foreach (string feature in features)
            {
                string text = after.Rows[i][Array.IndexOf(after.Headers, feature)];
                Assert.True(double.TryParse(text, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double number) && double.IsFinite(number),
                    $"Nonfinite normalized feature '{feature}' in row {i}.");
            }
        }
    }

    private static string[] ResolveSelectedFeatures(object result,
        IReadOnlyDictionary<string, byte[]> artifacts, string[] features, int expected)
    {
        using JsonDocument response = JsonDocument.Parse(JsonSerializer.Serialize(result));
        string[]? selected = FindExplicitSelection(response.RootElement, features, expected);
        if (selected is null && artifacts.TryGetValue("result.json", out byte[]? json))
        {
            using JsonDocument inner = JsonDocument.Parse(json);
            selected = FindExplicitSelection(inner.RootElement, features, expected);
        }
        if (selected is null && artifacts.TryGetValue("feature_scores.csv", out byte[]? scores))
            selected = SelectFromScores(scores, features, expected);
        if (selected is null && artifacts.TryGetValue("selected.csv", out byte[]? selectedCsv))
        {
            CsvTable table = ParseCsv(selectedCsv);
            string[] names = table.Headers.Where(features.Contains).ToArray();
            if (names.Length == expected)
                selected = names;
        }
        if (selected is null)
            throw new JsonException("SelectKBest returned no verifiable selected feature names. " +
                "Inspect saved feature-selection result/artifacts and extend ResolveSelectedFeatures " +
                "for the actual output contract; do not guess the columns.");
        Assert.Equal(expected, selected.Length);
        Assert.Equal(expected, selected.Distinct(StringComparer.Ordinal).Count());
        Assert.All(selected, feature => Assert.Contains(feature, features));
        // Maintain the original feature order for both downstream CSVs.
        return features.Where(selected.Contains).ToArray();
    }

    // Deliberately strict: do not treat a list of ALL available features as selected.
    private static string[]? FindExplicitSelection(JsonElement element,
        string[] features, int expected)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty prop in element.EnumerateObject())
            {
                string key = new string(prop.Name.Where(char.IsLetterOrDigit)
                    .Select(char.ToLowerInvariant).ToArray());
                if (key is "selectedfeatures" or "selectedfeaturenames" or
                    "selectedcolumns" or "selectedindices" or "selectedfeatureindices" or
                    "supportmask")
                {
                    if (prop.Value.ValueKind == JsonValueKind.Array)
                    {
                        JsonElement[] values = prop.Value.EnumerateArray().ToArray();
                        if (values.Length == expected && values.All(x => x.ValueKind == JsonValueKind.String))
                        {
                            string[] named = values.Select(x => x.GetString()!).ToArray();
                            if (named.All(features.Contains))
                                return named;
                        }
                        if (values.Length == expected && values.All(x =>
                            x.ValueKind == JsonValueKind.Number && x.TryGetInt32(out _)))
                        {
                            int[] indices = values.Select(x => x.GetInt32()).ToArray();
                            if (indices.All(i => i >= 0 && i < features.Length))
                                return indices.Select(i => features[i]).ToArray();
                        }
                        if (values.Length == features.Length && values.All(x =>
                            x.ValueKind is JsonValueKind.True or JsonValueKind.False))
                        {
                            string[] names = features.Where((_, i) => values[i].GetBoolean()).ToArray();
                            if (names.Length == expected)
                                return names;
                        }
                    }
                }
                string[]? child = FindExplicitSelection(prop.Value, features, expected);
                if (child is not null)
                    return child;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement child in element.EnumerateArray())
            {
                string[]? found = FindExplicitSelection(child, features, expected);
                if (found is not null)
                    return found;
            }
        }
        return null;
    }

    private static string[]? SelectFromScores(byte[] bytes, string[] features, int expected)
    {
        CsvTable table = ParseCsv(bytes);
        int featureAt = Array.FindIndex(table.Headers, c =>
            c.Equals("feature", StringComparison.OrdinalIgnoreCase) ||
            c.Equals("feature_name", StringComparison.OrdinalIgnoreCase) ||
            c.Equals("column", StringComparison.OrdinalIgnoreCase));
        int scoreAt = Array.FindIndex(table.Headers, c =>
            c.Equals("score", StringComparison.OrdinalIgnoreCase) ||
            c.Equals("scores", StringComparison.OrdinalIgnoreCase) ||
            c.Equals("f_score", StringComparison.OrdinalIgnoreCase));
        int supportAt = Array.FindIndex(table.Headers, c =>
            c.Equals("selected", StringComparison.OrdinalIgnoreCase) ||
            c.Equals("support", StringComparison.OrdinalIgnoreCase) ||
            c.Equals("is_selected", StringComparison.OrdinalIgnoreCase));
        if (featureAt < 0)
            return null;
        var rows = table.Rows.Where(row => features.Contains(row[featureAt])).ToArray();
        if (supportAt >= 0)
        {
            string[] supported = rows.Where(row =>
                row[supportAt].Equals("true", StringComparison.OrdinalIgnoreCase) ||
                row[supportAt] == "1").Select(row => row[featureAt]).Distinct().ToArray();
            if (supported.Length == expected)
                return supported;
        }
        // SelectKBest(score_func=f_classif) takes k highest scores. The score
        // artifact is authoritative; if it lacks numeric scores, fail explicitly.
        if (scoreAt < 0 || rows.Length != features.Length)
            return null;
        var ranked = new List<(string Name, double Score)>();
        foreach (string[] row in rows)
        {
            if (!double.TryParse(row[scoreAt], NumberStyles.Float,
                CultureInfo.InvariantCulture, out double value) || double.IsNaN(value))
                return null;
            ranked.Add((row[featureAt], value));
        }
        if (ranked.Select(x => x.Name).Distinct().Count() != features.Length)
            return null;
        var ordered = ranked.OrderByDescending(x => x.Score).ToArray();
        // Without a support mask, equal scores across the cutoff are ambiguous.
        if (ordered.Length > expected && ordered[expected - 1].Score == ordered[expected].Score)
            return null;
        return ordered.Take(expected).Select(x => x.Name).ToArray();
    }

    private static CsvTable RequireCsv(byte[] bytes, IEnumerable<string> features,
        string target, int minRows)
    {
        CsvTable table = ParseCsv(bytes);
        RequireColumns(table, features.Append(target).ToArray());
        Assert.True(table.Rows.Count >= minRows,
            $"Expected >= {minRows} CSV rows; found {table.Rows.Count}.");
        return table;
    }

    private static void RequireColumns(CsvTable table, string[] required)
    {
        Assert.Equal(table.Headers.Length, table.Headers.Distinct(StringComparer.Ordinal).Count());
        Assert.All(required, column => Assert.Contains(column, table.Headers));
    }

    private static CsvTable ParseCsv(byte[] bytes)
    {
        using MemoryStream stream = new(bytes, writable: false);
        using StreamReader reader = new(stream, new UTF8Encoding(false, true),
            detectEncodingFromByteOrderMarks: true);
        using TextFieldParser parser = new(reader)
        {
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");
        string[] columns = parser.ReadFields()
            ?? throw new FormatException("CSV is missing a header.");
        columns = columns.Select(x => x.Trim().TrimStart('\uFEFF')).ToArray();
        List<string[]> rows = new();
        while (!parser.EndOfData)
        {
            string[] values = parser.ReadFields()
                ?? throw new FormatException("CSV has unreadable rows.");
            if (values.Length != columns.Length)
                throw new FormatException("CSV row width differs from header.");
            rows.Add(values);
        }
        return new CsvTable(columns, rows);
    }

    private static byte[] EncodeCsv(CsvTable table)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(',', table.Headers.Select(EscapeCsv)));
        foreach (string[] row in table.Rows)
            sb.AppendLine(string.Join(',', row.Select(EscapeCsv)));
        return new UTF8Encoding(false).GetBytes(sb.ToString());
    }

    private static string EscapeCsv(string value) =>
        value.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;

    private static string RequireArtifact(IEnumerable<string>? artifacts, string filename) =>
        artifacts?.FirstOrDefault(path =>
            Path.GetFileName(path.Replace('\\', '/')).Equals(filename,
                StringComparison.OrdinalIgnoreCase))
        ?? throw new JsonException($"Result did not list required artifact '{filename}'.");

    private static IReadOnlyList<string> ArtifactPaths(object response)
    {
        using JsonDocument json = JsonDocument.Parse(JsonSerializer.Serialize(response));
        return EnumerateArtifactPaths(json.RootElement).Distinct(StringComparer.Ordinal).ToArray();
    }

    private static IEnumerable<string> EnumerateArtifactPaths(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty prop in root.EnumerateObject())
            {
                string key = new string(prop.Name.Where(char.IsLetterOrDigit)
                    .Select(char.ToLowerInvariant).ToArray());
                if (key == "artifactfiles" && prop.Value.ValueKind == JsonValueKind.Array)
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

    private static async Task PollAsync(string stage, Func<Task<string>> status,
        CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(6);
        for (; ; )
        {
            string value = await status();
            if (IsSuccess(value))
                return;
            if (IsFailed(value))
                Assert.Fail($"{stage}: job ended with status '{value}'.");
            if (DateTimeOffset.UtcNow >= deadline)
                throw new TimeoutException($"Timed out waiting for {stage} completion.");
            await Task.Delay(PollInterval, token);
        }
    }

    private static async Task TryReadLogAsync(string stage, RunLog log,
        Func<Task<object>> read, CancellationToken token = default)
    {
        try
        {
            object response = await read();
            log.Save(stage + "-log", response);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            // Log Analytics can lag job success. Still preserve the error and result.
            log.Error(stage + "-log-unavailable", ex);
        }
    }

    private static async Task<T> RetryAsync<T>(string stage, RunLog log,
        Func<Task<T>> action, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(2);
        for (; ; )
        {
            try
            {
                T response = await action();
                log.Save(stage, response!);
                return response;
            }
            catch (ParallelModelApiException ex) when (IsTransient(ex) && DateTimeOffset.UtcNow < deadline)
            {
                log.Error(stage + "-retry", ex);
                await Task.Delay(PollInterval, token);
            }
        }
    }

    private static async Task<byte[]> RetryBytesAsync(string stage, RunLog log,
        Func<Task<byte[]>> action, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(2);
        for (; ; )
        {
            try
            {
                byte[] bytes = await action();
                Assert.NotEmpty(bytes);
                // Log metadata only, never serialize binary payload bytes as JSON.
                log.Save(stage + "-downloaded", new
                {
                    downloaded_bytes = bytes.Length
                });
                return bytes;
            }
            catch (ParallelModelApiException ex) when (IsTransient(ex) && DateTimeOffset.UtcNow < deadline)
            {
                log.Error(stage + "-retry", ex);
                await Task.Delay(PollInterval, token);
            }
        }
    }

    private static bool IsSuccess(string? value) => value is not null &&
        (value.Equals("success", StringComparison.OrdinalIgnoreCase) ||
         value.Equals("succeeded", StringComparison.OrdinalIgnoreCase) ||
         value.Equals("completed", StringComparison.OrdinalIgnoreCase));

    private static bool IsFailed(string? value) => value is not null &&
        (value.Equals("error", StringComparison.OrdinalIgnoreCase) ||
         value.Equals("failed", StringComparison.OrdinalIgnoreCase) ||
         value.Equals("cancelled", StringComparison.OrdinalIgnoreCase) ||
         value.Equals("deadletter", StringComparison.OrdinalIgnoreCase) ||
         value.Equals("dead-lettered", StringComparison.OrdinalIgnoreCase));

    private static bool IsTransient(ParallelModelApiException ex) =>
        (int)ex.StatusCode is 404 or 408 or 409 or 429 or >= 500;

    private static async Task WaitToSendAsync(CancellationToken token)
    {
        await SendGate.WaitAsync(token);
        try
        {
            TimeSpan remaining = _previousSend + SendSpacing - DateTimeOffset.UtcNow;
            if (remaining > TimeSpan.Zero)
                await Task.Delay(remaining, token);
            _previousSend = DateTimeOffset.UtcNow;
        }
        finally { SendGate.Release(); }
    }
}
