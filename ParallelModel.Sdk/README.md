# ParallelModel SDK for .NET

ParallelModel.Sdk is the official .NET SDK for interacting with the ParallelModel platform, providing programmatic access to dataset generation, data preprocessing, machine learning, model management, pipeline orchestration and inference services.

## Installation

```powershell
dotnet add package ParallelModel.Sdk
```

## Features

- Client credentials authentication and automatic token refresh.
- Region-aware API communication.
- Model and blob storage management.
- Dataset generation and acquisition.
- Model selection and cross-validation.
- Missing-value imputation.
- Numerical and text preprocessing.
- Feature extraction and feature selection.
- Dimensionality reduction and random projection.
- Machine learning model training.
- Machine learning pipeline orchestration.
- Model prediction and inference.
- Asynchronous job management and artifact extraction.
- Strongly typed request and response models.

## Getting started

```csharp
using ParallelModel.Sdk;
using ParallelModel.Sdk.Authentication;

DefaultParallelModelAuthenticationOptions authenticationOptions =
    new DefaultParallelModelAuthenticationOptions
    {
        Region = "uk1",
        ClientId = "YOUR_CLIENT_ID",
        ClientSecret = "YOUR_CLIENT_SECRET"
    };

using ParallelModelClient parallelModelClient =
    new ParallelModelClient(authenticationOptions);

await parallelModelClient.AuthenticateAsync();
```

Keep client credentials secure. Do not commit client secrets to source control.

## SDK reference

- [ParallelModelClient specification](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ParallelModelClient-Specification.md)
- [Authentication source](https://github.com/parallelmodel/ParallelModel.DotNet/tree/master/ParallelModel.Sdk/Authentication)
- [Model management source](https://github.com/parallelmodel/ParallelModel.DotNet/tree/master/ParallelModel.Sdk/Shared/Model)
- [Blob storage source](https://github.com/parallelmodel/ParallelModel.DotNet/tree/master/ParallelModel.Sdk/Shared/Blob)

## Supported machine learning modules

| Module | SDK client | Specification |
|---|---|---|
| Dataset | `DatasetClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Dataset/Dataset-Specification.md) |
| Model Selection | `ModelSelectionClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/ModelSelection/ModelSelection-Specification.md) |
| Imputation | `ImputeClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Impute/Impute-Specification.md) |
| Preprocessing | `PreprocessingClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Preprocessing/Preprocessing-Specification.md) |
| Feature Extraction | `FeatureExtractionClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/FeatureExtraction/FEATURE-EXTRACTION-SDK-Specification.md) |
| Feature Selection | `FeatureSelectionClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/FeatureSelection/FeatureSelection-Specification.md) |
| Random Projection | `RandomProjectionClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/RandomProjection/RandomProjection-Specification.md) |
| Decomposition | `DecompositionClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Decomposition/Decomposition-SDK-Specification.md) |
| Clustering | `ClusterClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Cluster/CLUSTER-SDK-Specification.md) |
| Support Vector Machines | `SvmClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Svm/SVM-SDK-Specification.md) |
| Decision Trees | `TreeClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Tree/Tree-Specification.md) |
| Linear Models | `LinearModelClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/LinearModel/LinearModel-SDK-Specification.md) |
| Naive Bayes | `NaiveBayesClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/NaiveBayes/NAIVE-BAYES-SDK-Specification.md) |
| Nearest Neighbors | `NeighborsClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Neighbors/NEIGHBORS-SDK-Specification.md) |
| Kernel Ridge | `KernelRidgeClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/KernelRidge/KernelRidge-SDK-Verification.md) |
| Gaussian Processes | `GaussianProcessClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/GaussianProcess/GaussianProcess-SDK-Verification.md) |
| Isotonic Regression | `IsotonicClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Isotonic/ISOTONIC-SDK-Specification.md) |
| Neural Networks | `NeuralNetworkClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/NeuralNetwork/NeuralNetwork-SDK-Specification.md) |
| Ensemble Learning | `EnsembleClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Ensemble/Ensemble-SDK-Specification.md) |
| Prediction | `PredictClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Predict/Predict-Specification.md) |
| Pipeline | `PipelineClient` | [Documentation](https://github.com/parallelmodel/ParallelModel.DotNet/blob/master/ParallelModel.Sdk/ML/Pipeline/README.md) |

## Documentation

- Website: https://parallelmodel.io
- Documentation: https://docs.parallelmodel.io
- [SDK source code](https://github.com/parallelmodel/ParallelModel.DotNet/tree/master/ParallelModel.Sdk)

## Author

Created by Gayan Kuruppu.

## Version

1.0.0

## Copyright

Copyright © 2026 ParallelModel. All rights reserved.
