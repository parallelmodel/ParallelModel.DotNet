# ParallelModel SDK for .NET

[![NuGet](https://img.shields.io/nuget/v/ParallelModel.Sdk)](https://www.nuget.org/packages/ParallelModel.Sdk/) [![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/) [![Documentation](https://img.shields.io/badge/docs-ParallelModel-blue)](https://docs.parallelmodel.io)

The official .NET SDK for [ParallelModel](https://parallelmodel.io), a platform for building, training and deploying machine learning models. Use strongly typed C# requests to generate or upload datasets, prepare data, train models, extract artifacts and perform inference through remote APIs.

The SDK provides two complementary approaches: **standalone operations** for fine-grained control and **declarative pipelines** for orchestrating an entire machine learning workflow.

[Website](https://parallelmodel.io) · [Documentation](https://docs.parallelmodel.io) · [NuGet](https://www.nuget.org/packages/ParallelModel.Sdk/) · [GitHub](https://github.com/parallelmodel/ParallelModel.DotNet)

## Contents

- [Installation](#installation)
- [Configuration and authentication](#configuration-and-authentication)
- [Supported modules](#supported-modules)
- [Standalone operations](#standalone-operations)
- [Machine learning pipelines](#machine-learning-pipelines)
- [Complete pipeline example](#complete-pipeline-example)
- [Integration tests](#integration-tests)
- [Troubleshooting and security](#troubleshooting-and-security)
- [Build from source](#build-from-source)

## Installation

Requires the .NET 10 SDK/runtime and access to a ParallelModel account, client credentials, a model ID and an appropriate compute configuration. The SDK is publicly available on [NuGet](https://www.nuget.org/packages/ParallelModel.Sdk/). Version `1.0.0` is the initial public release.

```bash
dotnet new console -n ParallelModelDemo -f net10.0
cd ParallelModelDemo
dotnet add package ParallelModel.Sdk --version 1.0.0
```

For an existing project, run the package installation command from its project directory. To install the latest stable version without pinning a version:

```bash
dotnet add package ParallelModel.Sdk
```

Alternatively, use the Visual Studio Package Manager Console:

```powershell
Install-Package ParallelModel.Sdk -Version 1.0.0
```

Or add the package reference to your `.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="ParallelModel.Sdk" Version="1.0.0" />
</ItemGroup>
```

## Configuration and authentication

Set these environment variables in your application or development environment. The SDK accepts credentials explicitly; it does not require or automatically load a `.env` file. The supplied integration tests use a separate environment helper.

| Variable | Purpose | Example / placeholder |
|---|---|---|
| `PARALLELMODEL_REGION` | API region | `uk1` |
| `PARALLELMODEL_CLIENT_ID` | OAuth client identifier | `<client-id>` |
| `PARALLELMODEL_CLIENT_SECRET` | OAuth client secret | `<client-secret>` |
| `PARALLELMODEL_MODEL_ID` | Existing model identifier | `<model-guid>` |
| `PARALLELMODEL_COMPUTE_SIZE` | Provisioned compute size | `<compute-size>` |
| `PARALLELMODEL_ENCRYPTION_KEY_1` | Encryption key used for artifacts | `<valid-encryption-key>` |

For example, in PowerShell:

```powershell
$env:PARALLELMODEL_REGION = "uk1"
$env:PARALLELMODEL_CLIENT_ID = "<client-id>"
$env:PARALLELMODEL_CLIENT_SECRET = "<client-secret>"
$env:PARALLELMODEL_MODEL_ID = "<model-guid>"
$env:PARALLELMODEL_COMPUTE_SIZE = "<compute-size>"
$env:PARALLELMODEL_ENCRYPTION_KEY_1 = "<valid-encryption-key>"
```

Use the following as the common setup in `Program.cs`. Add any additional `using` directives from later examples at the top of the file, and append the selected example before the end of the application.

```csharp
using ParallelModel.Sdk;
using ParallelModel.Sdk.Authentication;

static string Required(string name) =>
    Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
        ? value : throw new InvalidOperationException($"Missing {name}");

Guid modelId = Guid.Parse(Required("PARALLELMODEL_MODEL_ID"));
string computeSize = Required("PARALLELMODEL_COMPUTE_SIZE");
string encryptionKey = Required("PARALLELMODEL_ENCRYPTION_KEY_1");

using var client = new ParallelModelClient(
    new DefaultParallelModelAuthenticationOptions
    {
        Region = Required("PARALLELMODEL_REGION"),
        ClientId = Required("PARALLELMODEL_CLIENT_ID"),
        ClientSecret = Required("PARALLELMODEL_CLIENT_SECRET"),
        Timeout = TimeSpan.FromSeconds(300),
        AutoRefreshToken = true,
        RefreshBeforeExpiry = TimeSpan.FromMinutes(2),
        RetryOnUnauthorized = true,
        MaxRetries = 3
    });

await client.AuthenticateAsync();
```

The authentication options default to the `client_credentials` grant, with Auth and Core base URLs of `https://api.parallelmodel.io/auth/` and `https://api.parallelmodel.io/core/`. The client supports token refresh, region-aware requests and cancellation tokens.

## Supported modules

| Category | Client property | Capability | Source documentation |
|---|---|---|---|
| Shared | `ModelClient` | Create, retrieve, list and delete models | [Source](https://github.com/parallelmodel/ParallelModel.DotNet/tree/master/ParallelModel.Sdk/Shared/Model) |
| Shared | `BlobClient` | Upload, update, download and delete files | [Source](https://github.com/parallelmodel/ParallelModel.DotNet/tree/master/ParallelModel.Sdk/Shared/Blob) |
| Data | `DatasetClient` | Generate and acquire datasets | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Dataset/Dataset-Specification.md) |
| Preparation | `ModelSelectionClient` | Train/test splitting and model selection | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/ModelSelection/ModelSelection-Specification.md) |
| Preparation | `ImputeClient` | Handle missing values | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Impute/Impute-Specification.md) |
| Preparation | `PreprocessingClient` | Scaling, encoding and transformations | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Preprocessing/Preprocessing-Specification.md) |
| Preparation | `FeatureExtractionClient` | Construct features from input data | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/FeatureExtraction/FeatureExtraction-Specification.md) |
| Preparation | `FeatureSelectionClient` | Select relevant features | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/FeatureSelection/FeatureSelection-Specification.md) |
| Preparation | `DecompositionClient` | Dimensionality reduction | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Decomposition/Decomposition-Specification.md) |
| Preparation | `RandomProjectionClient` | Random projections | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/RandomProjection/RandomProjection-Specification.md) |
| Training | `SvmClient` | Support vector machines | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Svm/Svm-Specification.md) |
| Training | `TreeClient` | Decision and extra trees | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Tree/Tree-Specification.md) |
| Training | `LinearModelClient` | Linear estimators and classifiers | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/LinearModel/LinearModel-Specification.md) |
| Training | `IsotonicClient` | Isotonic regression | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Isotonic/Isotonic-Specification.md) |
| Training | `NaiveBayesClient` | Naive Bayes classifiers | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/NaiveBayes/NaiveBayes-Specification.md) |
| Training | `KernelRidgeClient` | Kernel ridge regression | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/KernelRidge/KernelRidge-Verification.md) |
| Training | `GaussianProcessClient` | Gaussian process estimators | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/GaussianProcess/GaussianProcess-Verification.md) |
| Training | `NeighborsClient` | Nearest-neighbor methods | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Neighbors/Neighbors-Specification.md) |
| Training | `NeuralNetworkClient` | Neural network estimators | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/NeuralNetwork/NeuralNetwork-Specification.md) |
| Training | `EnsembleClient` | Forest, boosting, bagging, stacking and voting methods | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Ensemble/Ensemble-Specification.md) |
| Unsupervised | `ClusterClient` | Clustering algorithms | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Cluster/Cluster-Specification.md) |
| Inference | `PredictClient` | Prediction with trained models | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Predict/Predict-Specification.md) |
| Orchestration | `PipelineClient` | Configure and execute ordered ML steps | [Reference](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Pipeline/Pipeline-Specification.md) |

## Standalone operations

Use standalone clients when your application needs to control individual jobs, store intermediate outputs, or implement its own orchestration logic.

### 1. Upload an existing dataset

```csharp
var upload = await client.BlobClient.UploadAsync(
    modelId: modelId,
    filePath: "Datasets/pipeline.regression.csv",
    encryptionKey: encryptionKey,
    name: "pipeline.regression.csv",
    tags: ["dataset", "regression"]);
```

Retain the uploaded dataset blob identifier returned by the API for subsequent operations. The upload response uses `ParallelModelResponse`; inspect its returned payload rather than treating it as a typed dataset artifact.

### 2. Generate a dataset and retrieve artifacts

Add `using ParallelModel.Sdk.ML.Dataset.Models;` to `Program.cs`. The following example uses the request and response types from the dataset integration test, with a simplified job lifecycle.

```csharp
var request = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
{
    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
    {
        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadDiabetes,
        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams { Scaled = true }
    },
    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
    {
        Name = "datasets-load_diabetes.zip",
        Description = "Diabetes regression dataset",
        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
        Tags = ["datasets", "load_diabetes"]
    },
    RequestTimeoutSeconds = 300
};

var sent = await client.DatasetClient.SendAsync(
    modelId: modelId, request: request, computeSize: computeSize,
    outputEncryptionKey: encryptionKey);

Guid jobId = sent.JobId;
var deadline = DateTimeOffset.UtcNow.AddMinutes(10);

while (true)
{
    var response = await client.DatasetClient.StatusAsync(
        modelId: modelId, jobId: jobId, computeSize: computeSize);

    if (response is not ParallelModelDatasetStatusResponseModel.Success status)
        throw new InvalidOperationException("Status request failed.");

    string? state = status.Status?.ToLowerInvariant();
    if (state is "success" or "succeeded" or "completed") break;
    if (state is "error" or "failed" or "cancelled" or "canceled" or
        "deadletter" or "dead-lettered" or "deadlettered")
        throw new InvalidOperationException($"Job ended: {state}");
    if (DateTimeOffset.UtcNow >= deadline)
        throw new TimeoutException("Dataset job timed out.");

    await Task.Delay(TimeSpan.FromSeconds(30));
}

var logs = await client.DatasetClient.LogAsync(
    modelId: modelId, jobId: jobId, computeSize: computeSize);

var result = await client.DatasetClient.ResultAsync(
    modelId: modelId, jobId: jobId, computeSize: computeSize,
    inputEncryptionKey: encryptionKey);

foreach (string artifactPath in result.ArtifactFiles ?? Array.Empty<string>())
{
    var artifact = await client.DatasetClient.ExtractAsync(
        modelId: modelId, jobId: jobId, filePath: artifactPath,
        computeSize: computeSize, inputEncryptionKey: encryptionKey,
        outputEncryptionKey: encryptionKey);

    Console.WriteLine($"{artifactPath}: {artifact.UploadedBlobId}");
}
```

The full integration test additionally implements retries, persists raw responses, caches artifact identifiers and downloads extracted artifacts using `DatasetClient.DownloadBytesAsync`.

### 3. Prepare, train and predict

The typical standalone sequence is:

```mermaid
flowchart LR
    A[Generate or upload dataset] --> B[Model selection]
    B --> C[Imputation]
    C --> D[Optional feature transformations]
    D --> E[Model training]
    E --> F[Extract model.joblib]
    F --> G[PredictClient]
```

Each stage receives the relevant blob IDs and encryption keys. Typical asynchronous training or preparation jobs use `SendAsync`, `StatusAsync`, `LogAsync`, `ResultAsync` and `ExtractAsync`. Download helpers are available for supported modules. Method signatures and request/response types vary by module; prediction uses its own `SendAsync` contract.

Pass the extracted train/test artifacts and their actual feature schema into the next step. For model inference, use the extracted model artifact, not a ZIP containing the model. Prediction inputs must match the model's feature order and representation.

## Machine learning pipelines

Pipelines orchestrate remote jobs and transfer artifact references between stages. The current SDK implementation exposes both an existing-dataset entry point and a model-ID entry point for acquiring the dataset as a configured step.

```mermaid
flowchart TD
    A[DatasetGenerate] --> D[ModelSelection]
    B[DatasetUpload] --> D
    C[Existing dataset] --> D
    D --> E[Optional compatible transformations]
    E --> F[Trainer]
    F --> G[Extracted model]
    G --> H[Optional prediction]
    G --> I[Standalone PredictClient]
```

- Create with `client.PipelineClient.Create(modelId, options)` or `Create(PipelineInput, options)`.
- Configure ordered steps using `pipeline.Configure(...)` and execute using `RunAsync(...)`.
- Use `DatasetGenerate`, `DatasetUpload` or an existing dataset reference for input.
- Configure model selection and compatible optional transformation steps such as imputation, preprocessing, decomposition, feature extraction, feature selection and random projection.
- Choose a compatible training estimator; prediction may be configured as a subsequent step.

### Execution modes

| Mode | Intended use |
|---|---|
| `Training` | Training under the SDK's evaluation and transformation validation rules |
| `PreparationOnly` | Data acquisition and preparation without training or prediction |
| `DiagnosticTraining` | Integration and diagnostic training, with independent partition fitting only when explicitly enabled |

**Important:** the supplied VotingRegressor integration tests use `DiagnosticTraining` with `AllowIndependentPartitionFitForDiagnostics = true`. Independently fitting preprocessing on train and test data does not establish a valid held-out evaluation or production inference contract. Use train-fitted transformations on test and inference data and confirm `EvaluationReady` before treating metrics as evaluation-ready.

## Complete pipeline example

The following adapts the supplied `PipelineEnsembleDatasetUploadVotingRegressor` integration test into a console application. It performs dataset upload, an 80/20 split, mean imputation, standard scaling, weighted ensemble regression and a prediction on already-transformed features.

Place the CSV at `Datasets/pipeline.regression.csv` relative to your working directory (or adjust the path). It must include a numeric `target` column; the prediction vector below assumes the same eight-feature schema and ordering as the example test. The actual CSV was not included in the source archive.

Add these imports to the common setup:

```csharp
using ParallelModel.Sdk.ML.Pipeline;
using ParallelModel.Sdk.ML.Pipeline.Models;
using ParallelModel.Sdk.ML.ModelSelection.Models.Requests;
using ParallelModel.Sdk.ML.Impute.Models.Requests;
using ParallelModel.Sdk.ML.Preprocessing.Models.Requests;
using ParallelModel.Sdk.ML.Ensemble.Models.Requests;
```

Append the following after authentication:

```csharp
string datasetPath = "Datasets/pipeline.regression.csv";

var options = new PipelineOptions
{
    Mode = PipelineMode.DiagnosticTraining,
    AllowIndependentPartitionFitForDiagnostics = true,
    ComputeSize = computeSize,
    DefaultOutputKeyReference = "key",
    ResolveEncryptionKey = _ => encryptionKey,
    ApiTimeout = TimeSpan.FromSeconds(300),
    PollingInterval = TimeSpan.FromSeconds(30),
    StatusTimeout = TimeSpan.FromMinutes(30)
};

var pipeline = client.PipelineClient.Create(modelId, options);

pipeline.Configure(
    PipelineSteps.DatasetUpload(
        filePath: datasetPath,
        targetColumn: "target",
        dataKind: PipelineDataKind.Numeric
    ),
    PipelineSteps.ModelSelection((dataset, outputName) => new TrainTestSplitJobSendRequestModel
    {
        Input = new TrainTestSplitJobSendRequestModel.TrainTestSplitInputModel
        {
            InputBlobId = dataset.BlobId,
            FeatureColumns = dataset.FeatureColumns.ToList(),
            TargetColumn = dataset.TargetColumn!,
            FileFormat = dataset.FileFormat,
            AlgorithmType = "train_test_split",
            AlgorithmParams = new TrainTestSplitJobSendRequestModel.TrainTestSplitAlgorithmParamsModel
            {
                TestSize = 0.2,
                RandomState = 42,
                Shuffle = true,
                Stratify = false
            },
            Evaluation = new TrainTestSplitJobSendRequestModel.TrainTestSplitInputEvaluationModel
            {
                TestSize = 0.2,
                RandomState = 42,
                Shuffle = true,
                Stratify = false
            },
            GenerateGraphs = false
        },
        Output = new ParallelModelModelSelectionOutputModel { Name = outputName, Tags = ["pipeline", "model-selection"] },
        RequestTimeoutSeconds = 300
    }),
    PipelineSteps.Impute((partition, outputName) => new SimpleImputerJobSendRequestModel
    {
        Input = new SimpleImputerJobSendRequestModel.SimpleImputerInputModel
        {
            InputBlobId = partition.BlobId,
            ClassifierType = "SimpleImputer",
            ClassifierParams = new SimpleImputerJobSendRequestModel.SimpleImputerClassifierParamsModel
            {
                Strategy = "mean",
                AddIndicator = false,
                KeepEmptyFeatures = true
            },
            DataType = "numeric",
            FeatureColumns = partition.FeatureColumns.ToList(),
            FileFormat = partition.FileFormat,
            MissingTokens = ["", "NA", "NaN", "nan", "null", "?"],
            TargetColumn = partition.TargetColumn!,
            KeepOtherColumns = true,
            Evaluation = new SimpleImputerJobSendRequestModel.SimpleImputerEvaluationModel
            {
                TestSize = 0.2,
                RandomState = 42,
                Shuffle = true
            },
            GenerateGraphs = false
        },
        Output = new ParallelModelImputeOutputModel { Name = outputName, Tags = ["pipeline", "impute"] },
        RequestTimeoutSeconds = 300
    }),
    PipelineSteps.Preprocessing((partition, outputName) => new StandardScalerJobSendRequestModel
    {
        Input = new StandardScalerJobSendRequestModel.StandardScalerInputModel
        {
            InputBlobId = partition.BlobId,
            PreprocessorType = "StandardScaler",
            PreprocessorParams = new StandardScalerJobSendRequestModel.StandardScalerParams(),
            FeatureColumns = partition.FeatureColumns.ToList(),
            TargetColumn = partition.TargetColumn,
            FileFormat = partition.FileFormat,
            KeepOtherColumns = true,
            GenerateGraphs = true
        },
        Output = new ParallelModelPreprocessingOutputModel { Name = outputName, Tags = ["pipeline", "preprocessing"] },
        RequestTimeoutSeconds = 300
    }),
    PipelineSteps.Ensemble((partitions, outputName) => new VotingRegressorJobSendRequestModel
    {
        Input = new VotingRegressorJobSendRequestModel.VotingRegressorInputModel
        {
            TrainBlobId = partitions.Train.BlobId,
            TestBlobId = partitions.Test.BlobId,
            ClassifierType = "VotingRegressor",
            ClassifierParams = new VotingRegressorJobSendRequestModel.VotingRegressorClassifierParamsModel
            {
                Estimators = [
                    new VotingRegressorJobSendRequestModel.VotingRegressorClassifierParamsEstimatorModel
                    {
                        Name = "ridge",
                        EstimatorType = "Ridge",
                        EstimatorParams = new VotingRegressorJobSendRequestModel.VotingRegressorClassifierParamsEstimatorParamsModel
                        {
                            Alpha = 2.0
                        }
                    },
                    new VotingRegressorJobSendRequestModel.VotingRegressorClassifierParamsEstimatorModel
                    {
                        Name = "forest",
                        EstimatorType = "RandomForestRegressor",
                        EstimatorParams = new VotingRegressorJobSendRequestModel.VotingRegressorClassifierParamsEstimatorParamsModel
                        {
                            NEstimators = 18,
                            MaxDepth = 5
                        }
                    }
                ],
                Weights = [1.0, 2.0]
            },
            FeatureColumns = partitions.Train.FeatureColumns.ToList(),
            FileFormat = partitions.Train.FileFormat,
            DataType = "numeric_table",
            TargetColumn = partitions.Train.TargetColumn!,
            GenerateGraphs = true
        },
        Output = new ParallelModelEnsembleOutputModel { Name = outputName, Tags = ["pipeline", "ensemble"] },
        RequestTimeoutSeconds = 1800
    }),
    PipelineSteps.Predict(
        inferenceType: "Auto",
        inputKind: PipelinePredictionInputKind.Transformed,
        inputValues: new double[] { 0.2, -0.1, 0.4, -0.2, 0.1, 0.3, -0.4, 0.5 }
    )
);
 
var run = await pipeline.RunAsync(new PipelineCallbacks
{
    OnResponse = (response, _) =>
    {
        Console.WriteLine($"{response.Module}/{response.Algorithm} | " +
                          $"{response.Partition} | {response.Operation}");
        return Task.CompletedTask;
    }
});

Console.WriteLine($"Status: {run.Status}; EvaluationReady: {run.EvaluationReady}");

if (run.Status == PipelineExecutionStatus.Cancelled)
    throw new OperationCanceledException("Pipeline cancelled.", run.Failure?.Exception);
if (run.Status != PipelineExecutionStatus.Succeeded)
    throw new InvalidOperationException("Pipeline failed.", run.Failure?.Exception);

Console.WriteLine($"Model blob: {run.Model?.ModelBlobId}");
Console.WriteLine($"Prediction: {run.Prediction}");
```

### Alternative: generate the dataset within the pipeline

For the generated-dataset variant, add `using ParallelModel.Sdk.ML.Dataset.Models;` and replace the `PipelineSteps.DatasetUpload(...)` step with:

```csharp
PipelineSteps.DatasetGenerate(
    packageType: DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
    algorithmType: DatasetPredefinedValues.DatasetAlgorithmTypes.LoadDiabetes,
    algorithmParams: new ScikitLearnDatasetAlgorithmParams()
),
```

The diabetes dataset uses a different feature schema from the uploaded regression example. Adapt the prediction vector to the generated dataset's actual transformed feature count and order; do not reuse the eight-value upload vector unchanged.

### Callbacks and results

| API | Purpose |
|---|---|
| `OnResponse` | Observe response events across operations |
| `OnSend`, `OnStatus`, `OnLogs`, `OnResult`, `OnExtract` | Observe individual job operations |
| `OnUpload`, `OnDownload`, `OnInspect`, `OnPredict` | Observe dataset or prediction operations |
| `OnStepCompleted`, `OnError` | Observe completed steps and failures |
| `PipelineRunResult.Status` | Final execution status |
| `PipelineRunResult.Steps` | Step-level job responses and artifact references |
| `PipelineRunResult.Model` | Extracted trained model reference |
| `PipelineRunResult.FinalPartitions` | Final training/test artifacts |
| `PipelineRunResult.Prediction` | Prediction response, when produced |
| `PipelineRunResult.EvaluationReady` | Whether the run reports evaluation readiness |

## Integration tests

The accompanying test source archive contains 139 C# files: 23 standalone test classes/files and 116 pipeline scenarios (58 generated-dataset and 58 uploaded-dataset variants). Standalone theory files can contain multiple test cases. This is source coverage, not a count of passing tests.

| Pipeline family | Generated | Uploaded |
|---|---:|---:|
| SVM | 6 | 6 |
| Tree | 4 | 4 |
| Linear model | 8 | 8 |
| Isotonic | 1 | 1 |
| Naive Bayes | 5 | 5 |
| Kernel ridge | 1 | 1 |
| Gaussian process | 2 | 2 |
| Neighbors | 10 | 10 |
| Neural network | 3 | 3 |
| Ensemble | 18 | 18 |

The files use xUnit and live SDK requests. To run them, use the full repository's `ParallelModel.Sdk.UnitTests` project, including its helper classes, cache support, project configuration and datasets. The supplied test ZIP contains only C# test sources; it is not a standalone runnable test project.

```bash
dotnet test ParallelModel.Sdk.UnitTests/ParallelModel.Sdk.UnitTests.csproj --filter "Category=Integration"
dotnet test ParallelModel.Sdk.UnitTests/ParallelModel.Sdk.UnitTests.csproj --filter "FullyQualifiedName~PipelineEnsembleDatasetUploadVotingRegressor"
dotnet test ParallelModel.Sdk.UnitTests/ParallelModel.Sdk.UnitTests.csproj --filter "FullyQualifiedName~PipelineEnsembleDatasetGenerateVotingRegressor"
```

The category filter selects explicitly tagged integration tests; standalone theories may not carry the same trait. Run standalone dependency stages in order if they rely on prior cache entries. Live jobs can consume compute and storage resources.

## Troubleshooting and security

| Issue | Check |
|---|---|
| Authentication or authorization failure | Region, client credentials and API permissions |
| Model or blob not found | Model ID, region, artifact ID and access permissions |
| Missing dataset | CSV path, target column and expected dataset schema |
| Training or prediction failure | Feature count/order, compatible estimator and input data type |
| Decryption or extraction failure | Correct key for the input and output artifacts |
| Job timeout | Status responses, service logs, compute size and configured deadlines |
| Evaluation not ready | Whether transformations were fitted on training data and applied consistently to test data |

Never commit client secrets, encryption keys, access tokens, `.env` files or sensitive test outputs. Store secrets in a server-side secret manager or protected environment configuration. In web applications, invoke the SDK from the trusted ASP.NET Core backend rather than exposing client credentials in browser code. Avoid logging raw API responses containing sensitive data.

## Build from source

```bash
git clone https://github.com/parallelmodel/ParallelModel.DotNet.git
cd ParallelModel.DotNet
dotnet build ParallelModel.Sdk/ParallelModel.Sdk.csproj -c Release
dotnet pack ParallelModel.Sdk/ParallelModel.Sdk.csproj -c Release
```

The package project targets `net10.0`, generates XML documentation and includes this README in the NuGet package. Release packages are generated under `ParallelModel.Sdk/bin/Release/`.

## Documentation and support

- [ParallelModel website](https://parallelmodel.io)
- [Documentation and tutorials](https://docs.parallelmodel.io)
- [NuGet package](https://www.nuget.org/packages/ParallelModel.Sdk/)
- [SDK repository](https://github.com/parallelmodel/ParallelModel.DotNet)
- [GitHub issues](https://github.com/parallelmodel/ParallelModel.DotNet/issues)

The examples reflect the supplied SDK source and integration-test snapshot. The older pipeline specification describes an earlier architecture in which dataset acquisition and prediction were external; the current code includes both as pipeline steps. The examples have not been compiled or executed against the live service for this README.

## Author and copyright

Created by Gayan Kuruppu.

Copyright © 2026 ParallelModel. All rights reserved.
