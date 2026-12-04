using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.LinearModel.Models.Requests;
using ParallelModel.Sdk.UnitTests.Attributes;
using ParallelModel.Sdk.UnitTests.Cache;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Text.Json;
using static ParallelModel.Sdk.UnitTests.Helpers.MLLinearModelHelper;

namespace ParallelModel.Sdk.UnitTests
{
    [Collection("LinearModel")]
    public sealed class LinearModel
    {
        private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(300);
        private static readonly SharedSendThrottle SendThrottle = new(TimeSpan.FromSeconds(12));
        private static readonly string[] Algorithms =
        [
            "LogisticRegression", "LogisticRegressionCV", "PassiveAggressiveClassifier", "Perceptron",
            "RidgeClassifier", "RidgeClassifierCV", "SGDClassifier", "SGDOneClassSVM"
        ];

        public static TheoryData<string, string, string, string, string> LinearModelRequests =>
            PreprocessingAttribute.GetRequests(typeof(LinearModel), nameof(Run), AlgorithmsFor);

        private static string[] AlgorithmsFor(string dataset, string preprocessing) => (dataset, preprocessing) switch
        {
            (_, "label_binarize") => [],
            ("LoadDiabetes" or "MakeRegression", _) => ["SGDOneClassSVM"],
            _ => Algorithms
        };

        [Theory]
        [MemberData(nameof(LinearModelRequests))]
        [Trait("Category", "Integration")]
        [Preprocessing(dataset: "LoadDiabetes", modelselection: "TrainTestSplit", impute: "SimpleImputer", preprocessing: "StandardScaler")]
        [Preprocessing(dataset: "LoadDiabetes", modelselection: "TrainTestSplit", impute: "SimpleImputer", preprocessing: "KBinsDiscretizer")]
        [Preprocessing(dataset: "LoadDiabetes", modelselection: "TrainTestSplit", impute: "SimpleImputer", preprocessing: "normalize")]
        [Preprocessing(dataset: "LoadDiabetes", modelselection: "TrainTestSplit", impute: "SimpleImputer", preprocessing: "QuantileTransformer")]
        [Preprocessing(dataset: "LoadBreastCancer", modelselection: "TrainTestSplit", impute: "SimpleImputer", preprocessing: "StandardScaler")]
        [Preprocessing(dataset: "LoadBreastCancer", modelselection: "TrainTestSplit", impute: "SimpleImputer", preprocessing: "FunctionTransformer")]
        [Preprocessing(dataset: "LoadBreastCancer", modelselection: "TrainTestSplit", impute: "SimpleImputer", preprocessing: "KBinsDiscretizer")]
        [Preprocessing(dataset: "LoadBreastCancer", modelselection: "TrainTestSplit", impute: "SimpleImputer", preprocessing: "normalize")]
        [Preprocessing(dataset: "LoadBreastCancer", modelselection: "TrainTestSplit", impute: "SimpleImputer", preprocessing: "QuantileTransformer")]
        public async Task Run(string dataset, string modelselection, string impute, string preprocessing,
            string linearModelAlgorithm)
        {
            // 1. Initialise the client and output paths.
            SharedEnvironmentHelper.LoadEnvIfAvailable();
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid modelId = SharedEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
            string computeSize = SharedEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
            string encryptionKey = SharedEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");
            TimeSpan pollingInterval = TimeSpan.FromSeconds(30);
            ParallelModelClient parallelModelClient = new(new DefaultParallelModelAuthenticationOptions
            {
                Region = SharedEnvironmentHelper.Required("PARALLELMODEL_REGION"),
                ClientId = SharedEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
                ClientSecret = SharedEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
                Timeout = ApiTimeout,
                AutoRefreshToken = true,
                RefreshBeforeExpiry = TimeSpan.FromMinutes(2),
                RetryOnUnauthorized = true,
                MaxRetries = 3
            });

            string outputRoot = SharedEnvironmentHelper.OutputDirectory;
            string runId = Guid.NewGuid().ToString("N");
            string outputDirectory = Path.Combine(outputRoot, "linearmodel",
                $"{dataset}-{modelselection}-{impute}-{preprocessing}", linearModelAlgorithm, runId);
            string cacheDirectory = SharedEnvironmentHelper.CacheDirectory;
            Directory.CreateDirectory(Path.Combine(outputDirectory, "artifacts"));
            int responseFileNumber = 0;

            // 2. Resolve transformed train/test blobs and their shared input columns.
            (TransformedInput train, TransformedInput test) = await LoadInputsAsync(
                cacheDirectory, dataset, modelselection, impute, preprocessing, cancellationToken);
            async Task<string[]> ReadColumnsAsync(TransformedInput entry)
            {
                byte[] bytes = await RequestAsync($"read-{entry.Partition}", () =>
                    parallelModelClient.PreprocessingClient.DownloadBytesAsync(modelId: modelId, jobId: entry.JobId,
                        blobId: entry.BlobId, computeSize: computeSize, inputEncryptionKey: encryptionKey,
                        timeout: ApiTimeout, cancellationToken: cancellationToken),
                    maximumAttempts: 5, saveJson: false);
                return ReadHeader(bytes, entry.Partition);
            }
            (string[] features, string? target) = ResolveColumns(await ReadColumnsAsync(train),
                await ReadColumnsAsync(test), supervised: linearModelAlgorithm != "SGDOneClassSVM");

            // 3. Save and send the concrete request once.
            await SendThrottle.WaitForSendSlotAsync(cancellationToken);
            string requestFileName = $"{++responseFileNumber:000}-request.json";
            JsonElement sent = await RequestAsync("send", () => SendLinearModelAsync(parallelModelClient, modelId,
                computeSize, encryptionKey, train.BlobId, test.BlobId, features, target, dataset,
                $"{dataset}-{modelselection}-{impute}-{preprocessing}-{linearModelAlgorithm}.zip",
                preprocessing, linearModelAlgorithm, outputDirectory, requestFileName, cancellationToken));
            Guid jobId = RequiredProperty(sent, "jobId", "job_id").GetGuid();

            // 4. Save each status response until the job reaches a terminal state.
            DateTimeOffset statusDeadline = DateTimeOffset.UtcNow.AddMinutes(10);
            for (int attempt = 1; ; attempt++)
            {
                JsonElement statusResponse = await RequestAsync($"status-{attempt:000}", () =>
                    parallelModelClient.LinearModelClient.StatusAsync(
                        modelId, jobId, computeSize, ApiTimeout, cancellationToken),
                    maximumAttempts: 5, retryDeadline: statusDeadline);
                JsonElement statusValue = RequiredProperty(statusResponse, "status");
                string? jobStatus = statusValue.ValueKind == JsonValueKind.String ? statusValue.GetString() : null;
                switch (jobStatus?.ToLowerInvariant())
                {
                    case "success" or "succeeded" or "completed":
                        break;
                    case null or "error" or "failed" or "cancelled" or "canceled" or "deadletter"
                        or "dead-lettered" or "deadlettered" or "dead_letter" or "dead-letter":
                        try
                        {
                            await RequestAsync("logs", GetLogsAsync);
                        }
                        catch (Exception) when (!cancellationToken.IsCancellationRequested)
                        {
                            // RequestAsync has already attempted to save the log error.
                        }

                        throw new InvalidOperationException(
                            $"Job {jobId} returned a status error or ended with status '{jobStatus}'. See saved responses.");
                    default:
                        if (DateTimeOffset.UtcNow >= statusDeadline)
                            throw new TimeoutException($"Status polling expired for job {jobId}.");
                        await Task.Delay(pollingInterval, cancellationToken);
                        continue;
                }

                break;
            }

            // 5. Retrieve logs once after terminal success.
            try
            {
                await RequestAsync("logs", GetLogsAsync);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested && (exception switch
            {
                ParallelModelApiException error => (int)error.StatusCode is 408 or 409 or 429 or >= 500 ||
                    ((int)error.StatusCode == 404 && error.Detail?.Contains("job failed", StringComparison.OrdinalIgnoreCase) != true),
                HttpRequestException or TimeoutException or TaskCanceledException => true,
                _ => false
            }))
            { /* The optional log request error was saved. */
            }

            // 6. Retrieve the original result.
            JsonElement result = await RequestAsync("result", () => parallelModelClient.LinearModelClient.ResultAsync(
                modelId, jobId, computeSize, encryptionKey, timeout: ApiTimeout, cancellationToken: cancellationToken),
                maximumAttempts: int.MaxValue, retryDeadline: DateTimeOffset.UtcNow.AddMinutes(5));

            // 7. Extract and download the result and all declared artifacts.
            string[] paths = ArtifactPaths(result).Distinct(StringComparer.Ordinal).ToArray();
            if (paths.Length == 0)
                throw new InvalidOperationException($"LinearModel job {jobId} returned no artifact paths.");
            List<LinearModelCacheEntry> outputs = new();
            for (int index = 0; index < paths.Length; index++)
            {
                string path = paths[index];
                JsonElement extracted = await RequestAsync("extract", () => parallelModelClient.LinearModelClient.ExtractAsync(
                    modelId, jobId, path, computeSize, encryptionKey, encryptionKey, timeout: ApiTimeout,
                    cancellationToken: cancellationToken), maximumAttempts: 5);
                Guid blobId = RequiredProperty(extracted, "uploadedBlobId", "uploaded_blob_id").GetGuid();
                byte[] bytes = await RequestAsync("download", () => parallelModelClient.LinearModelClient.DownloadBytesAsync(
                    modelId, jobId, blobId, computeSize, encryptionKey, ApiTimeout, cancellationToken),
                    maximumAttempts: 5, saveJson: false);
                await SharedArtifactHelper.SaveAsync(outputDirectory, index + 1, path, bytes, cancellationToken);
                foreach (TransformedInput input in new[] { train, test })
                    outputs.Add(new(dataset, modelselection, impute, preprocessing, linearModelAlgorithm,
                        input.Partition, blobId, path, input.BlobId, input.BlobId, input.ImputedBlobId,
                        train.BlobId, test.BlobId, jobId, runId));
            }

            // 8. Replace this case atomically after all downloads succeed.
            await SharedCacheHelper.UpdateAsync<List<LinearModelCacheEntry>>(cacheDirectory, LinearModelCacheEntry.FileName, current =>
            {
                current ??= new();
                current.RemoveAll(entry => entry.Matches(dataset, modelselection, impute, preprocessing, linearModelAlgorithm));
                current.AddRange(outputs);
                return current.OrderBy(entry => entry.Dataset, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Modelselection, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Impute, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Preprocessing, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Linearmodelalgo, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Partition, StringComparer.Ordinal)
                    .ThenBy(entry => entry.ArtifactPath, StringComparer.Ordinal).ToList();
            }, cancellationToken);

            Task<JsonElement> GetLogsAsync() => parallelModelClient.LinearModelClient.LogAsync(
                modelId, jobId, computeSize, TimeSpan.FromSeconds(30), cancellationToken);

            async Task<T> RequestAsync<T>(string stage, Func<Task<T>> request,
                int maximumAttempts = 1, bool saveJson = true, DateTimeOffset? retryDeadline = null)
            {
                for (int attempt = 1; ; attempt++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    T response;
                    try
                    {
                        response = await request();
                    }
                    catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
                    {
                        await SharedResponseHelper.SaveExceptionAsync(outputDirectory,
                            $"{++responseFileNumber:000}-{stage}-attempt-{attempt:000}-error.txt",
                            exception, cancellationToken);
                        bool transient = exception switch
                        {
                            ParallelModelApiException error => (int)error.StatusCode is 408 or 409 or 429 or >= 500 ||
                                ((int)error.StatusCode == 404 && error.Detail?.Contains("job failed", StringComparison.OrdinalIgnoreCase) != true),
                            HttpRequestException or TimeoutException or TaskCanceledException => true,
                            _ => false
                        };
                        if (attempt >= maximumAttempts || !transient ||
                            (retryDeadline.HasValue && DateTimeOffset.UtcNow + pollingInterval >= retryDeadline.Value))
                            throw;
                        await Task.Delay(pollingInterval, cancellationToken);
                        continue;
                    }

                    if (saveJson)
                        await SharedResponseHelper.SaveAsync(outputDirectory,
                            $"{++responseFileNumber:000}-{stage}.json", response, cancellationToken);
                    return response;
                }
            }
        }

        private static async Task<JsonElement> SendLinearModelAsync(ParallelModelClient parallelModelClient, Guid modelId,
            string computeSize, string encryptionKey, Guid trainBlobId, Guid testBlobId, string[] featureColumns,
            string? trainTarget, string dataset, string outputName, string preprocessing, string linearModelAlgorithm,
            string outputDirectory, string requestFileName, CancellationToken cancellationToken)
        {
            ParallelModelLinearModelOutputModel parallelModelLinearModelOutputModel = new()
            {
                Name = outputName,
                Description = "Linear Model integration test using cached numerical preprocessing outputs",
                RecordType = "Generic",
                AccessTier = "Hot",
                Tags = ["linearmodel", dataset, preprocessing, linearModelAlgorithm]
            };

            async Task<JsonElement> SendTypedAsync<TRequest>(TRequest linearModelJobSendRequestModel)
                where TRequest : class, IParallelModelLinearModelSendRequest
            {
                await SharedResponseHelper.SaveAsync(outputDirectory, requestFileName, linearModelJobSendRequestModel, cancellationToken);
                return await parallelModelClient.LinearModelClient.SendAsync(modelId, linearModelJobSendRequestModel,
                    computeSize, encryptionKey, encryptionKey, encryptionKey, ApiTimeout, cancellationToken);
            }

            return linearModelAlgorithm switch
            {
                "LogisticRegression" => await SendTypedAsync(new LogisticRegressionJobSendRequestModel
                {
                    Input = new LogisticRegressionJobSendRequestModel.LogisticRegressionInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "LogisticRegression",
                        ClassifierParams = new Dictionary<string, JsonElement>(),
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget!,
                        GenerateGraphs = true
                    },
                    Output = parallelModelLinearModelOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                "LogisticRegressionCV" => await SendTypedAsync(new LogisticRegressionCVJobSendRequestModel
                {
                    Input = new LogisticRegressionCVJobSendRequestModel.LogisticRegressionCVInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "LogisticRegressionCV",
                        ClassifierParams = new Dictionary<string, JsonElement>(),
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget!,
                        GenerateGraphs = true
                    },
                    Output = parallelModelLinearModelOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                "PassiveAggressiveClassifier" => await SendTypedAsync(new PassiveAggressiveClassifierJobSendRequestModel
                {
                    Input = new PassiveAggressiveClassifierJobSendRequestModel.PassiveAggressiveClassifierInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "PassiveAggressiveClassifier",
                        ClassifierParams = new Dictionary<string, JsonElement>(),
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget!,
                        GenerateGraphs = true
                    },
                    Output = parallelModelLinearModelOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                "Perceptron" => await SendTypedAsync(new PerceptronJobSendRequestModel
                {
                    Input = new PerceptronJobSendRequestModel.PerceptronInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "Perceptron",
                        ClassifierParams = new Dictionary<string, JsonElement>(),
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget!,
                        GenerateGraphs = true
                    },
                    Output = parallelModelLinearModelOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                "RidgeClassifier" => await SendTypedAsync(new RidgeClassifierJobSendRequestModel
                {
                    Input = new RidgeClassifierJobSendRequestModel.RidgeClassifierInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "RidgeClassifier",
                        ClassifierParams = new Dictionary<string, JsonElement>(),
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget!,
                        GenerateGraphs = true
                    },
                    Output = parallelModelLinearModelOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                "RidgeClassifierCV" => await SendTypedAsync(new RidgeClassifierCVJobSendRequestModel
                {
                    Input = new RidgeClassifierCVJobSendRequestModel.RidgeClassifierCVInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "RidgeClassifierCV",
                        ClassifierParams = new Dictionary<string, JsonElement>(),
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget!,
                        GenerateGraphs = true
                    },
                    Output = parallelModelLinearModelOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                "SGDClassifier" => await SendTypedAsync(new SGDClassifierJobSendRequestModel
                {
                    Input = new SGDClassifierJobSendRequestModel.SGDClassifierInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "SGDClassifier",
                        ClassifierParams = new Dictionary<string, JsonElement>(),
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget!,
                        GenerateGraphs = true
                    },
                    Output = parallelModelLinearModelOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                "SGDOneClassSVM" => await SendTypedAsync(new SGDOneClassSVMJobSendRequestModel
                {
                    Input = new SGDOneClassSVMJobSendRequestModel.SGDOneClassSVMInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "SGDOneClassSVM",
                        ClassifierParams = new Dictionary<string, JsonElement>(),
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = null,
                        GenerateGraphs = true
                    },
                    Output = parallelModelLinearModelOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                _ => throw new NotSupportedException(linearModelAlgorithm)
            };
        }
    }
}
