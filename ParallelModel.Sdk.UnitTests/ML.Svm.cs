using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.ML.Svm.Models.Requests;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Reflection;
using System.Text.Json;
using static ParallelModel.Sdk.UnitTests.Helpers.TestCacheHelper;
using static ParallelModel.Sdk.UnitTests.Helpers.TestInputMetadataHelper;
using static ParallelModel.Sdk.UnitTests.Helpers.TestJobHelper;
using static ParallelModel.Sdk.UnitTests.Helpers.TestResponseWriterHelper;

namespace ParallelModel.Sdk.UnitTests
{
    [Collection("SvmIntegration")]
    public sealed class Svm
    {
        [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
        public sealed class FeatureSelectionAttribute(string dataset, string modelselection,
            string impute, string preprocessing, string featureselection) : Attribute
        {
            public string Dataset { get; } = dataset;
            public string ModelSelection { get; } = modelselection;
            public string Impute { get; } = impute;
            public string Preprocessing { get; } = preprocessing;
            public string FeatureSelection { get; } = featureselection;
        }

        public static TheoryData<string, string, string, string, string, string> SvmRequests
        {
            get
            {
                TheoryData<string, string, string, string, string, string> svmRequests = new();
                foreach (FeatureSelectionAttribute featureSelectionAttribute in typeof(Svm)
                    .GetMethod(nameof(Run))!.GetCustomAttributes<FeatureSelectionAttribute>()
                    .DistinctBy(attribute => (attribute.Dataset, attribute.ModelSelection, attribute.Impute,
                        attribute.Preprocessing, attribute.FeatureSelection)))
                {
                    foreach (string svmAlgorithm in AlgorithmsFor(featureSelectionAttribute.Dataset))
                        svmRequests.Add(featureSelectionAttribute.Dataset, featureSelectionAttribute.ModelSelection,
                            featureSelectionAttribute.Impute, featureSelectionAttribute.Preprocessing,
                            featureSelectionAttribute.FeatureSelection, svmAlgorithm);
                }
                return svmRequests;
            }
        }

        private static string[] AlgorithmsFor(string dataset) => dataset switch
        {
            "LoadDiabetes" => ["LinearSVR", "NuSVR", "SVR", "OneClassSVM"],
            "LoadBreastCancer" => ["l1_min_c", "LinearSVC", "NuSVC", "SVC", "OneClassSVM"],
            _ => throw new NotSupportedException($"No svm task mapping for '{dataset}'.")
        };

        internal sealed record SvmCacheEntry(
            string Dataset, string Modelselection, string Impute, string Preprocessing, string Featureextrac,
            string Svmalgo, string Partition, Guid BlobId, string ArtifactPath, Guid InputBlobId, Guid FeatureSelectionBlobId,
            Guid PreprocessingBlobId, Guid? ImputedBlobId, Guid TrainBlobId, Guid TestBlobId, Guid JobId);

        private static bool SameCacheEntry(SvmCacheEntry entry, SvmCacheEntry newEntry) =>
          Same(entry.Dataset, newEntry.Dataset) && Same(entry.Modelselection, newEntry.Modelselection) &&
          Same(entry.Impute, newEntry.Impute) && Same(entry.Preprocessing, newEntry.Preprocessing) &&
          Same(entry.Featureextrac, newEntry.Featureextrac) && Same(entry.Svmalgo, newEntry.Svmalgo) &&
          Same(entry.Partition, newEntry.Partition) && Same(entry.ArtifactPath, newEntry.ArtifactPath);

        [Theory]
        [MemberData(nameof(SvmRequests))]
        [Trait("Category", "Integration")]
        [FeatureSelection(dataset: "LoadDiabetes", modelselection: "TrainTestSplit", impute: "SimpleImputer",
            preprocessing: "StandardScaler", featureselection: "RFE")]
        [FeatureSelection(dataset: "LoadBreastCancer", modelselection: "TrainTestSplit", impute: "SimpleImputer",
            preprocessing: "StandardScaler", featureselection: "RFE")]
        public async Task Run(string dataset, string modelselection, string impute, string preprocessing,
            string featureselection, string svmAlgorithm)
        {
            TestEnvironmentHelper.LoadEnvIfAvailable();
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            string cacheDirectory = Path.Combine(TestResponseWriterHelper.GetOutputRoot(), "cache");
            (FeatureSelectionCacheEntry trainCacheEntry, FeatureSelectionCacheEntry testCacheEntry) =
                await TestCacheHelper.LoadFeatureSelectionAsync(cacheDirectory, dataset, modelselection, impute,
                    preprocessing, featureselection, cancellationToken);
            ScopedRunLog runLog = new(TestResponseWriterHelper.Svm,
                $"{dataset}-{modelselection}-{impute}-{preprocessing}-{featureselection}", svmAlgorithm, cancellationToken);

            Func<string, object, Task> SaveAsync = runLog.SaveAsync;
            try
            {
                Guid? trainImputedBlobId = null;
                Guid? testImputedBlobId = null;
                await SaveAsync("input-cache", new
                {
                    train = trainCacheEntry,
                    test = testCacheEntry
                });
                Guid modelId = TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
                string computeSize = TestEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
                string encryptionKey = TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");
                ParallelModelClient parallelModelClient = new(new DefaultParallelModelAuthenticationOptions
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
                Guid trainBlobId = trainCacheEntry.BlobId;
                Guid testBlobId = testCacheEntry.BlobId;
                InputMetadata inputMetadata = await ReadCsvMetadataAsync(
                    parallelModelClient,
                    modelId,
                    trainBlobId,
                    testBlobId,
                    encryptionKey,
                    cancellationToken);
                string[] featureColumns = inputMetadata.FeatureColumns;
                string trainTarget = inputMetadata.TargetColumn ?? "target";
                await SaveAsync("training-input", new
                {
                    trainBlobId,
                    testBlobId,
                    featureColumns,
                    targetColumn = svmAlgorithm == "OneClassSVM" ? null : trainTarget
                });
                ParallelModelSvmOutputModel parallelModelSvmOutputModel = new ParallelModelSvmOutputModel()
                {
                    Name = $"{dataset}-{modelselection}-{impute}-{preprocessing}-{featureselection}-{svmAlgorithm}.zip",
                    Description = "SVM integration test using cached feature selection outputs",
                    RecordType = "Generic",
                    AccessTier = "Hot",
                    Tags = ["svm", dataset, featureselection, svmAlgorithm]
                };
                async Task<JsonElement> SendTypedAsync<TRequest>(TRequest svmJobSendRequestModel)
                    where TRequest : class, IParallelModelSvmSendRequest
                {
                    await SaveAsync("send-request", svmJobSendRequestModel);
                    await WaitToSendAsync(cancellationToken);
                    return await parallelModelClient.SvmClient.SendAsync(modelId, svmJobSendRequestModel,
                        computeSize, encryptionKey, encryptionKey, encryptionKey, ApiTimeout, cancellationToken);
                }

                JsonElement sendResponse = svmAlgorithm switch
                {
                    "l1_min_c" => await SendTypedAsync(new L1MinCJobSendRequestModel
                    {
                        Input = new L1MinCJobSendRequestModel.L1MinCInputModel
                        {
                            TrainBlobId = trainBlobId,
                            TestBlobId = testBlobId,
                            ClassifierType = "l1_min_c",
                            ClassifierParams = JsonSerializer.SerializeToElement(new { }),
                            FeatureColumns = featureColumns.ToList(),
                            FileFormat = "csv",
                            TargetColumn = trainTarget,
                            GenerateGraphs = true
                        },
                        Output = parallelModelSvmOutputModel,
                        RequestTimeoutSeconds = 300
                    }),
                    "LinearSVC" => await SendTypedAsync(new LinearSVCJobSendRequestModel
                    {
                        Input = new LinearSVCJobSendRequestModel.LinearSVCInputModel
                        {
                            TrainBlobId = trainBlobId,
                            TestBlobId = testBlobId,
                            ClassifierType = "LinearSVC",
                            ClassifierParams = JsonSerializer.SerializeToElement(new { }),
                            FeatureColumns = featureColumns.ToList(),
                            FileFormat = "csv",
                            TargetColumn = trainTarget,
                            GenerateGraphs = true
                        },
                        Output = parallelModelSvmOutputModel,
                        RequestTimeoutSeconds = 300
                    }),
                    "LinearSVR" => await SendTypedAsync(new LinearSVRJobSendRequestModel
                    {
                        Input = new LinearSVRJobSendRequestModel.LinearSVRInputModel
                        {
                            TrainBlobId = trainBlobId,
                            TestBlobId = testBlobId,
                            ClassifierType = "LinearSVR",
                            ClassifierParams = JsonSerializer.SerializeToElement(new { }),
                            FeatureColumns = featureColumns.ToList(),
                            FileFormat = "csv",
                            TargetColumn = trainTarget,
                            GenerateGraphs = true
                        },
                        Output = parallelModelSvmOutputModel,
                        RequestTimeoutSeconds = 300
                    }),
                    "NuSVC" => await SendTypedAsync(new NuSVCJobSendRequestModel
                    {
                        Input = new NuSVCJobSendRequestModel.NuSVCInputModel
                        {
                            TrainBlobId = trainBlobId,
                            TestBlobId = testBlobId,
                            ClassifierType = "NuSVC",
                            ClassifierParams = JsonSerializer.SerializeToElement(new { }),
                            FeatureColumns = featureColumns.ToList(),
                            FileFormat = "csv",
                            TargetColumn = trainTarget,
                            GenerateGraphs = true
                        },
                        Output = parallelModelSvmOutputModel,
                        RequestTimeoutSeconds = 300
                    }),
                    "NuSVR" => await SendTypedAsync(new NuSVRJobSendRequestModel
                    {
                        Input = new NuSVRJobSendRequestModel.NuSVRInputModel
                        {
                            TrainBlobId = trainBlobId,
                            TestBlobId = testBlobId,
                            ClassifierType = "NuSVR",
                            ClassifierParams = JsonSerializer.SerializeToElement(new { }),
                            FeatureColumns = featureColumns.ToList(),
                            FileFormat = "csv",
                            TargetColumn = trainTarget,
                            GenerateGraphs = true
                        },
                        Output = parallelModelSvmOutputModel,
                        RequestTimeoutSeconds = 300
                    }),
                    "OneClassSVM" => await SendTypedAsync(new OneClassSVMJobSendRequestModel
                    {
                        Input = new OneClassSVMJobSendRequestModel.OneClassSVMInputModel
                        {
                            TrainBlobId = trainBlobId,
                            TestBlobId = testBlobId,
                            ClassifierType = "OneClassSVM",
                            ClassifierParams = JsonSerializer.SerializeToElement(new { }),
                            FeatureColumns = featureColumns.ToList(),
                            FileFormat = "csv",
                            TargetColumn = null,
                            GenerateGraphs = true
                        },
                        Output = parallelModelSvmOutputModel,
                        RequestTimeoutSeconds = 300
                    }),
                    "SVC" => await SendTypedAsync(new SVCJobSendRequestModel
                    {
                        Input = new SVCJobSendRequestModel.SVCInputModel
                        {
                            TrainBlobId = trainBlobId,
                            TestBlobId = testBlobId,
                            ClassifierType = "SVC",
                            ClassifierParams = JsonSerializer.SerializeToElement(new { }),
                            FeatureColumns = featureColumns.ToList(),
                            FileFormat = "csv",
                            TargetColumn = trainTarget,
                            GenerateGraphs = true
                        },
                        Output = parallelModelSvmOutputModel,
                        RequestTimeoutSeconds = 300
                    }),
                    "SVR" => await SendTypedAsync(new SVRJobSendRequestModel
                    {
                        Input = new SVRJobSendRequestModel.SVRInputModel
                        {
                            TrainBlobId = trainBlobId,
                            TestBlobId = testBlobId,
                            ClassifierType = "SVR",
                            ClassifierParams = JsonSerializer.SerializeToElement(new { }),
                            FeatureColumns = featureColumns.ToList(),
                            FileFormat = "csv",
                            TargetColumn = trainTarget,
                            GenerateGraphs = true
                        },
                        Output = parallelModelSvmOutputModel,
                        RequestTimeoutSeconds = 300
                    }),
                    _ => throw new NotSupportedException(svmAlgorithm)
                };
                await CompleteAsync(sendResponse, svmAlgorithm,
                    svmAlgorithm == "l1_min_c" ? ["result.json"] : ["model.joblib", "result.json"],
                    jobId => parallelModelClient.SvmClient.StatusAsync(modelId, jobId, computeSize, ApiTimeout, cancellationToken),
                    jobId => parallelModelClient.SvmClient.LogAsync(modelId, jobId, computeSize, TimeSpan.FromSeconds(30), cancellationToken),
                    jobId => parallelModelClient.SvmClient.ResultAsync(modelId, jobId, computeSize, encryptionKey, timeout: ApiTimeout, cancellationToken: cancellationToken),
                    (jobId, artifactPath) => parallelModelClient.SvmClient.ExtractAsync(modelId, jobId, artifactPath, computeSize, encryptionKey, encryptionKey, timeout: ApiTimeout, cancellationToken: cancellationToken),
                    (jobId, blobId) => parallelModelClient.SvmClient.DownloadBytesAsync(modelId, jobId, blobId, computeSize, encryptionKey, ApiTimeout, cancellationToken),
                    async (jobId, blobId, artifactPath) =>
                    {
                        SvmCacheEntry trainOutputCacheEntry = new(dataset, modelselection, impute, preprocessing,
                            featureselection, svmAlgorithm, "train", blobId, artifactPath, trainBlobId,
                            trainCacheEntry.BlobId, trainCacheEntry.InputBlobId, trainImputedBlobId, trainBlobId, testBlobId, jobId);
                        SvmCacheEntry testOutputCacheEntry = new(dataset, modelselection, impute, preprocessing,
                            featureselection, svmAlgorithm, "test", blobId, artifactPath, testBlobId,
                            testCacheEntry.BlobId, testCacheEntry.InputBlobId, testImputedBlobId, trainBlobId, testBlobId, jobId);
                        await UpsertAsync(cacheDirectory, "ml.svm.json", new SvmCacheEntry[] { trainOutputCacheEntry, testOutputCacheEntry }, SameCacheEntry, cancellationToken);
                    }, runLog, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await runLog.ErrorAsync(exception);
                throw;
            }
        }
    }
}
