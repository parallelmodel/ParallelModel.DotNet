namespace ParallelModel.Sdk.UnitTests;

 
public sealed class PipelineEnsembleDatasetUploadStackingRegressor(Xunit.ITestOutputHelper testOutputHelper)
{
    [Xunit.Fact]
    [Xunit.Trait("Category", "Integration")]
    public async System.Threading.Tasks.Task Run()
    {
        ParallelModel.Sdk.UnitTests.PipelineTestLogger pipelineTestLogger = new ParallelModel.Sdk.UnitTests.PipelineTestLogger(
            testOutputHelper,
            "9.10.2.ML.Pipeline.Dataset.ModelSelection.Impute.Preprocessing.Ensemble.StackingRegressor.text");
        try
        {
            ParallelModel.Sdk.UnitTests.Helpers.SharedEnvironmentHelper.LoadEnvIfAvailable();
            System.Threading.CancellationToken cancellationToken = Xunit.TestContext.Current.CancellationToken;
            System.Guid modelId = ParallelModel.Sdk.UnitTests.Helpers.SharedEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
            string computeSize = ParallelModel.Sdk.UnitTests.Helpers.SharedEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
            string encryptionKey = ParallelModel.Sdk.UnitTests.Helpers.SharedEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");
            System.TimeSpan timeSpan1 = System.TimeSpan.FromSeconds(300);
            System.TimeSpan timeSpan2 = System.TimeSpan.FromSeconds(30);
            ParallelModel.Sdk.ParallelModelClient parallelModelClient = new ParallelModel.Sdk.ParallelModelClient(new ParallelModel.Sdk.Authentication.DefaultParallelModelAuthenticationOptions
            {
                Region = ParallelModel.Sdk.UnitTests.Helpers.SharedEnvironmentHelper.Required("PARALLELMODEL_REGION"),
                ClientId = ParallelModel.Sdk.UnitTests.Helpers.SharedEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
                ClientSecret = ParallelModel.Sdk.UnitTests.Helpers.SharedEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
                Timeout = timeSpan1,
                AutoRefreshToken = true,
                RefreshBeforeExpiry = System.TimeSpan.FromMinutes(2),
                RetryOnUnauthorized = true,
                MaxRetries = 3
            });
            try
            {
                ParallelModel.Sdk.ML.Pipeline.Models.PipelineOptions pipelineOptions = new ParallelModel.Sdk.ML.Pipeline.Models.PipelineOptions
                {
                    Mode = ParallelModel.Sdk.ML.Pipeline.Models.PipelineMode.DiagnosticTraining,
                    AllowIndependentPartitionFitForDiagnostics = true,
                    ComputeSize = computeSize,
                    DefaultOutputKeyReference = "key",
                    ResolveEncryptionKey = _ => encryptionKey,
                    ApiTimeout = timeSpan1,
                    PollingInterval = timeSpan2,
                    StatusTimeout = System.TimeSpan.FromMinutes(30)
                };
                System.IO.DirectoryInfo? directoryInfo = new System.IO.DirectoryInfo(System.AppContext.BaseDirectory);
                string datasetFileName = "pipeline.regression.csv";
                while (directoryInfo is not null &&
                    !System.IO.File.Exists(System.IO.Path.Combine(directoryInfo.FullName, "Datasets", datasetFileName)))
                    directoryInfo = directoryInfo.Parent;
                string datasetFilePath = directoryInfo is null
                    ? throw new System.IO.FileNotFoundException($"Dataset not found: Datasets/{datasetFileName}")
                    : System.IO.Path.Combine(directoryInfo.FullName, "Datasets", datasetFileName);
                ParallelModel.Sdk.ML.Pipeline.ParallelModelPipeline parallelModelPipeline = parallelModelClient.PipelineClient
                    .Create(modelId, pipelineOptions);
                parallelModelPipeline.Configure(
                    ParallelModel.Sdk.ML.Pipeline.PipelineSteps.DatasetUpload(
                        filePath: datasetFilePath,
                        targetColumn: "target",
                        dataKind: ParallelModel.Sdk.ML.Pipeline.Models.PipelineDataKind.Numeric
                    ),
                    ParallelModel.Sdk.ML.Pipeline.PipelineSteps.ModelSelection((dataset, outputName) => new ParallelModel.Sdk.ML.ModelSelection.Models.Requests.TrainTestSplitJobSendRequestModel
                    {
                        Input = new ParallelModel.Sdk.ML.ModelSelection.Models.Requests.TrainTestSplitJobSendRequestModel.TrainTestSplitInputModel
                        {
                            InputBlobId = dataset.BlobId,
                            FeatureColumns = System.Linq.Enumerable.ToList(dataset.FeatureColumns),
                            TargetColumn = dataset.TargetColumn!,
                            FileFormat = dataset.FileFormat,
                            AlgorithmType = "train_test_split",
                            AlgorithmParams = new ParallelModel.Sdk.ML.ModelSelection.Models.Requests.TrainTestSplitJobSendRequestModel.TrainTestSplitAlgorithmParamsModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true,
                                Stratify = false
                            },
                            Evaluation = new ParallelModel.Sdk.ML.ModelSelection.Models.Requests.TrainTestSplitJobSendRequestModel.TrainTestSplitInputEvaluationModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true,
                                Stratify = false
                            },
                            GenerateGraphs = false
                        },
                        Output = new ParallelModel.Sdk.ML.ModelSelection.Models.Requests.ParallelModelModelSelectionOutputModel { Name = outputName, Tags = ["pipeline", "model-selection"] },
                        RequestTimeoutSeconds = 300
                    }),
                    ParallelModel.Sdk.ML.Pipeline.PipelineSteps.Impute((partition, outputName) => new ParallelModel.Sdk.ML.Impute.Models.Requests.SimpleImputerJobSendRequestModel
                    {
                        Input = new ParallelModel.Sdk.ML.Impute.Models.Requests.SimpleImputerJobSendRequestModel.SimpleImputerInputModel
                        {
                            InputBlobId = partition.BlobId,
                            ClassifierType = "SimpleImputer",
                            ClassifierParams = new ParallelModel.Sdk.ML.Impute.Models.Requests.SimpleImputerJobSendRequestModel.SimpleImputerClassifierParamsModel
                            {
                                Strategy = "mean",
                                AddIndicator = false,
                                KeepEmptyFeatures = true
                            },
                            DataType = "numeric",
                            FeatureColumns = System.Linq.Enumerable.ToList(partition.FeatureColumns),
                            FileFormat = partition.FileFormat,
                            MissingTokens = ["", "NA", "NaN", "nan", "null", "?"],
                            TargetColumn = partition.TargetColumn!,
                            KeepOtherColumns = true,
                            Evaluation = new ParallelModel.Sdk.ML.Impute.Models.Requests.SimpleImputerJobSendRequestModel.SimpleImputerEvaluationModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true
                            },
                            GenerateGraphs = false
                        },
                        Output = new ParallelModel.Sdk.ML.Impute.Models.Requests.ParallelModelImputeOutputModel { Name = outputName, Tags = ["pipeline", "impute"] },
                        RequestTimeoutSeconds = 300
                    }),
                    ParallelModel.Sdk.ML.Pipeline.PipelineSteps.Preprocessing((partition, outputName) => new ParallelModel.Sdk.ML.Preprocessing.Models.Requests.StandardScalerJobSendRequestModel
                    {
                        Input = new ParallelModel.Sdk.ML.Preprocessing.Models.Requests.StandardScalerJobSendRequestModel.StandardScalerInputModel
                        {
                            InputBlobId = partition.BlobId,
                            PreprocessorType = "StandardScaler",
                            PreprocessorParams = new ParallelModel.Sdk.ML.Preprocessing.Models.Requests.StandardScalerJobSendRequestModel.StandardScalerParams(),
                            FeatureColumns = System.Linq.Enumerable.ToList(partition.FeatureColumns),
                            TargetColumn = partition.TargetColumn,
                            FileFormat = partition.FileFormat,
                            KeepOtherColumns = true,
                            GenerateGraphs = true
                        },
                        Output = new ParallelModel.Sdk.ML.Preprocessing.Models.Requests.ParallelModelPreprocessingOutputModel { Name = outputName, Tags = ["pipeline", "preprocessing"] },
                        RequestTimeoutSeconds = 300
                    }),
                    ParallelModel.Sdk.ML.Pipeline.PipelineSteps.Ensemble((partitions, outputName) => new ParallelModel.Sdk.ML.Ensemble.Models.Requests.StackingRegressorJobSendRequestModel
                    {
                        Input = new ParallelModel.Sdk.ML.Ensemble.Models.Requests.StackingRegressorJobSendRequestModel.StackingRegressorInputModel
                        {
                            TrainBlobId = partitions.Train.BlobId,
                            TestBlobId = partitions.Test.BlobId,
                            ClassifierType = "StackingRegressor",
                            ClassifierParams = new ParallelModel.Sdk.ML.Ensemble.Models.Requests.StackingRegressorJobSendRequestModel.StackingRegressorClassifierParamsModel
                            {
                                Estimators = [
                                    new ParallelModel.Sdk.ML.Ensemble.Models.Requests.StackingRegressorJobSendRequestModel.StackingRegressorClassifierParamsEstimatorModel
                                    {
                                        Name = "tree",
                                        EstimatorType = "DecisionTreeRegressor",
                                        EstimatorParams = new ParallelModel.Sdk.ML.Ensemble.Models.Requests.StackingRegressorJobSendRequestModel.StackingRegressorClassifierParamsEstimatorParamsModel
                                        {
                                            MaxDepth = 4
                                        }
                                    },
                                    new ParallelModel.Sdk.ML.Ensemble.Models.Requests.StackingRegressorJobSendRequestModel.StackingRegressorClassifierParamsEstimatorModel
                                    {
                                        Name = "ridge",
                                        EstimatorType = "Ridge",
                                        EstimatorParams = new ParallelModel.Sdk.ML.Ensemble.Models.Requests.StackingRegressorJobSendRequestModel.StackingRegressorClassifierParamsEstimatorParamsModel
                                        {
                                            Alpha = 1.0
                                        }
                                    }
                                ],
                                FinalEstimator = new ParallelModel.Sdk.ML.Ensemble.Models.Requests.StackingRegressorJobSendRequestModel.StackingRegressorClassifierParamsEstimatorModel
                                {
                                    Name = "final",
                                    EstimatorType = "Ridge",
                                    EstimatorParams = new ParallelModel.Sdk.ML.Ensemble.Models.Requests.StackingRegressorJobSendRequestModel.StackingRegressorClassifierParamsEstimatorParamsModel
                                    {
                                        Alpha = 1.0
                                    }
                                },
                                Cv = 3,
                                Passthrough = true
                            },
                            FeatureColumns = System.Linq.Enumerable.ToList(partitions.Train.FeatureColumns),
                            FileFormat = partitions.Train.FileFormat,
                            DataType = "numeric_table",
                            TargetColumn = partitions.Train.TargetColumn!,
                            GenerateGraphs = true
                        },
                        Output = new ParallelModel.Sdk.ML.Ensemble.Models.Requests.ParallelModelEnsembleOutputModel { Name = outputName, Tags = ["pipeline", "ensemble"] },
                        RequestTimeoutSeconds = 1800
                    }),
                    ParallelModel.Sdk.ML.Pipeline.PipelineSteps.Predict(
                        inferenceType: "Auto",
                        inputKind: ParallelModel.Sdk.ML.Pipeline.Models.PipelinePredictionInputKind.Transformed,
                        inputValues: new double[] { 0.2, -0.1, 0.4, -0.2, 0.1, 0.3, -0.4, 0.5 }
                    )
                );
                ParallelModel.Sdk.ML.Pipeline.Models.PipelineRunResult pipelineRunResult = await parallelModelPipeline.RunAsync(new ParallelModel.Sdk.ML.Pipeline.Models.PipelineCallbacks
                {
                    OnResponse = (pipelineResponseEvent, _) =>
                    {
                        pipelineTestLogger.WriteLine($"{pipelineResponseEvent.Module}/{pipelineResponseEvent.Algorithm} | {pipelineResponseEvent.Partition} | {pipelineResponseEvent.Operation}");
                        pipelineTestLogger.WriteLine(System.Text.Json.JsonSerializer.Serialize(pipelineResponseEvent.Response, pipelineResponseEvent.Response.GetType()));
                        return System.Threading.Tasks.Task.CompletedTask;
                    }
                }, cancellationToken);
                pipelineTestLogger.WriteLine($"Pipeline status: {pipelineRunResult.Status}; EvaluationReady: {pipelineRunResult.EvaluationReady}");
                if (pipelineRunResult.Status == ParallelModel.Sdk.ML.Pipeline.Models.PipelineExecutionStatus.Cancelled)
                    throw new System.OperationCanceledException("Pipeline cancelled.", pipelineRunResult.Failure?.Exception);
                if (pipelineRunResult.Status != ParallelModel.Sdk.ML.Pipeline.Models.PipelineExecutionStatus.Succeeded)
                    throw new System.InvalidOperationException("Pipeline failed.", pipelineRunResult.Failure?.Exception);
            }
            finally
            {
                parallelModelClient.Dispose();
            }
        }
        catch (System.Exception exception)
        {
            pipelineTestLogger.WriteLine(exception.ToString());
            throw;
        }
        finally
        {
            pipelineTestLogger.Save();
        }
    }
}
