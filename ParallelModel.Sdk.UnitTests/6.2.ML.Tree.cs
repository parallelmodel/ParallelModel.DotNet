using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Tree.Models.Requests;
using ParallelModel.Sdk.UnitTests.Attributes;
using ParallelModel.Sdk.UnitTests.Cache;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Text.Json;
using static ParallelModel.Sdk.UnitTests.Helpers.MLTreeHelper;

namespace ParallelModel.Sdk.UnitTests
{
    [Collection("Tree")]
    public sealed class Tree
    {
        private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(300);
        private static readonly SharedSendThrottle SendThrottle = new(TimeSpan.FromSeconds(12));
        private static readonly string[] Algorithms =
            ["DecisionTreeClassifier", "DecisionTreeRegressor", "ExtraTreeClassifier", "ExtraTreeRegressor"];

        public static TheoryData<string, string, string, string, string> TreeRequests =>
            PreprocessingAttribute.GetRequests(typeof(Tree), nameof(Run), AlgorithmsFor);

        private static string[] AlgorithmsFor(string dataset, string preprocessing) => (dataset, preprocessing) switch
        {
            (_, "label_binarize") => [],
            ("LoadDiabetes" or "MakeRegression", _) => ["DecisionTreeRegressor", "ExtraTreeRegressor"],
            ("LoadBreastCancer" or "LoadWine" or "MakeClassification", _) => ["DecisionTreeClassifier", "ExtraTreeClassifier"],
            _ => Algorithms
        };

        [Theory]
        [MemberData(nameof(TreeRequests))]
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
            string treeAlgorithm)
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
            string outputDirectory = Path.Combine(outputRoot, "tree",
                $"{dataset}-{modelselection}-{impute}-{preprocessing}", treeAlgorithm, runId);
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
            (string[] features, string target) = ResolveColumns(await ReadColumnsAsync(train),
                await ReadColumnsAsync(test));

            // 3. Save and send the concrete request once.
            await SendThrottle.WaitForSendSlotAsync(cancellationToken);
            string requestFileName = $"{++responseFileNumber:000}-request.json";
            JsonElement sent = await RequestAsync("send", () => SendTreeAsync(parallelModelClient, modelId,
                computeSize, encryptionKey, train.BlobId, test.BlobId, features, target, dataset,
                $"{dataset}-{modelselection}-{impute}-{preprocessing}-{treeAlgorithm}.zip",
                preprocessing, treeAlgorithm, outputDirectory, requestFileName, cancellationToken));
            Guid jobId = RequiredProperty(sent, "jobId", "job_id").GetGuid();

            // 4. Save each status response until the job reaches a terminal state.
            DateTimeOffset statusDeadline = DateTimeOffset.UtcNow.AddMinutes(10);
            for (int attempt = 1; ; attempt++)
            {
                JsonElement statusResponse = await RequestAsync($"status-{attempt:000}", () =>
                    parallelModelClient.TreeClient.StatusAsync(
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
            JsonElement result = await RequestAsync("result", () => parallelModelClient.TreeClient.ResultAsync(
                modelId, jobId, computeSize, encryptionKey, timeout: ApiTimeout, cancellationToken: cancellationToken),
                maximumAttempts: int.MaxValue, retryDeadline: DateTimeOffset.UtcNow.AddMinutes(5));

            // 7. Extract and download the result and all declared artifacts.
            string[] paths = ArtifactPaths(result).Distinct(StringComparer.Ordinal).ToArray();
            if (paths.Length == 0)
                throw new InvalidOperationException($"Tree job {jobId} returned no artifact paths.");
            List<TreeCacheEntry> outputs = new();
            for (int index = 0; index < paths.Length; index++)
            {
                string path = paths[index];
                JsonElement extracted = await RequestAsync("extract", () => parallelModelClient.TreeClient.ExtractAsync(
                    modelId, jobId, path, computeSize, encryptionKey, encryptionKey, timeout: ApiTimeout,
                    cancellationToken: cancellationToken), maximumAttempts: 5);
                Guid blobId = RequiredProperty(extracted, "uploadedBlobId", "uploaded_blob_id").GetGuid();
                byte[] bytes = await RequestAsync("download", () => parallelModelClient.TreeClient.DownloadBytesAsync(
                    modelId, jobId, blobId, computeSize, encryptionKey, ApiTimeout, cancellationToken),
                    maximumAttempts: 5, saveJson: false);
                await SharedArtifactHelper.SaveAsync(outputDirectory, index + 1, path, bytes, cancellationToken);
                foreach (TransformedInput input in new[] { train, test })
                    outputs.Add(new(dataset, modelselection, impute, preprocessing, treeAlgorithm,
                        input.Partition, blobId, path, input.BlobId, input.BlobId, input.ImputedBlobId,
                        train.BlobId, test.BlobId, jobId, runId));
            }

            // 8. Replace this case atomically after all downloads succeed.
            await SharedCacheHelper.UpdateAsync<List<TreeCacheEntry>>(cacheDirectory, TreeCacheEntry.FileName, current =>
            {
                current ??= new();
                current.RemoveAll(entry => entry.Matches(dataset, modelselection, impute, preprocessing, treeAlgorithm));
                current.AddRange(outputs);
                return current.OrderBy(entry => entry.Dataset, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Modelselection, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Impute, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Preprocessing, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Treealgo, StringComparer.Ordinal)
                    .ThenBy(entry => entry.Partition, StringComparer.Ordinal)
                    .ThenBy(entry => entry.ArtifactPath, StringComparer.Ordinal).ToList();
            }, cancellationToken);

            Task<JsonElement> GetLogsAsync() => parallelModelClient.TreeClient.LogAsync(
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

        private static async Task<JsonElement> SendTreeAsync(ParallelModelClient parallelModelClient, Guid modelId,
            string computeSize, string encryptionKey, Guid trainBlobId, Guid testBlobId, string[] featureColumns,
            string trainTarget, string dataset, string outputName, string preprocessing, string treeAlgorithm,
            string outputDirectory, string requestFileName, CancellationToken cancellationToken)
        {
            ParallelModelTreeOutputModel parallelModelTreeOutputModel = new()
            {
                Name = outputName,
                Description = "Tree integration test using cached numerical preprocessing outputs",
                RecordType = "Generic",
                AccessTier = "Hot",
                Tags = ["tree", dataset, preprocessing, treeAlgorithm]
            };
            async Task<JsonElement> SendTypedAsync<TRequest>(TRequest treeJobSendRequestModel)
                where TRequest : class, IParallelModelTreeSendRequest
            {
                await SharedResponseHelper.SaveAsync(outputDirectory, requestFileName, treeJobSendRequestModel, cancellationToken);
                return await parallelModelClient.TreeClient.SendAsync(modelId, treeJobSendRequestModel,
                    computeSize, encryptionKey, encryptionKey, encryptionKey, ApiTimeout, cancellationToken);
            }

            return treeAlgorithm switch
            {
                "DecisionTreeClassifier" => await SendTypedAsync(new DecisionTreeClassifierJobSendRequestModel
                {
                    Input = new DecisionTreeClassifierJobSendRequestModel.DecisionTreeClassifierInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "DecisionTreeClassifier",
                        ClassifierParams = new DecisionTreeClassifierJobSendRequestModel.DecisionTreeClassifierParamsModel
                        {
                            Criterion = "gini",
                            Splitter = "best",
                            RandomState = 42
                        },
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget,
                        TreeArtifacts = new DecisionTreeClassifierJobSendRequestModel.DecisionTreeClassifierTreeArtifactsModel
                        {
                            PlotMaxDepth = 4,
                            TextMaxDepth = 10,
                            DotMaxDepth = null,
                            Precision = 3,
                            Filled = true,
                            Rounded = true,
                            NodeIds = true,
                            Proportion = false,
                            Fontsize = 8
                        }
                    },
                    Output = parallelModelTreeOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                "DecisionTreeRegressor" => await SendTypedAsync(new DecisionTreeRegressorJobSendRequestModel
                {
                    Input = new DecisionTreeRegressorJobSendRequestModel.DecisionTreeRegressorInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "DecisionTreeRegressor",
                        ClassifierParams = new DecisionTreeRegressorJobSendRequestModel.DecisionTreeRegressorParamsModel
                        {
                            Criterion = "squared_error",
                            Splitter = "best",
                            RandomState = 42
                        },
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget,
                        TreeArtifacts = new DecisionTreeRegressorJobSendRequestModel.DecisionTreeRegressorTreeArtifactsModel
                        {
                            PlotMaxDepth = 4,
                            TextMaxDepth = 10,
                            DotMaxDepth = null,
                            Precision = 3,
                            Filled = true,
                            Rounded = true,
                            NodeIds = true,
                            Proportion = false,
                            Fontsize = 8
                        }
                    },
                    Output = parallelModelTreeOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                "ExtraTreeClassifier" => await SendTypedAsync(new ExtraTreeClassifierJobSendRequestModel
                {
                    Input = new ExtraTreeClassifierJobSendRequestModel.ExtraTreeClassifierInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "ExtraTreeClassifier",
                        ClassifierParams = new ExtraTreeClassifierJobSendRequestModel.ExtraTreeClassifierParamsModel
                        {
                            Criterion = "gini",
                            Splitter = "random",
                            MaxFeatures = "sqrt",
                            RandomState = 42
                        },
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget,
                        TreeArtifacts = new ExtraTreeClassifierJobSendRequestModel.ExtraTreeClassifierTreeArtifactsModel
                        {
                            PlotMaxDepth = 4,
                            TextMaxDepth = 10,
                            DotMaxDepth = null,
                            Precision = 3,
                            Filled = true,
                            Rounded = true,
                            NodeIds = true,
                            Proportion = false,
                            Fontsize = 8
                        }
                    },
                    Output = parallelModelTreeOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                "ExtraTreeRegressor" => await SendTypedAsync(new ExtraTreeRegressorJobSendRequestModel
                {
                    Input = new ExtraTreeRegressorJobSendRequestModel.ExtraTreeRegressorInputModel
                    {
                        TrainBlobId = trainBlobId,
                        TestBlobId = testBlobId,
                        ClassifierType = "ExtraTreeRegressor",
                        ClassifierParams = new ExtraTreeRegressorJobSendRequestModel.ExtraTreeRegressorParamsModel
                        {
                            Criterion = "squared_error",
                            Splitter = "random",
                            MaxFeatures = 1.0,
                            RandomState = 42
                        },
                        FeatureColumns = featureColumns.ToList(),
                        FileFormat = "csv",
                        TargetColumn = trainTarget,
                        TreeArtifacts = new ExtraTreeRegressorJobSendRequestModel.ExtraTreeRegressorTreeArtifactsModel
                        {
                            PlotMaxDepth = 4,
                            TextMaxDepth = 10,
                            DotMaxDepth = null,
                            Precision = 3,
                            Filled = true,
                            Rounded = true,
                            NodeIds = true,
                            Proportion = false,
                            Fontsize = 8
                        }
                    },
                    Output = parallelModelTreeOutputModel,
                    RequestTimeoutSeconds = 300
                }),
                _ => throw new NotSupportedException(treeAlgorithm)
            };
        }
    }
}
