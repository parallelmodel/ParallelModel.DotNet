# ModelSelection SDK specification

**Module:** Model selection  
**Source archive:** `ModelSelection` (42 C# files)  
**Namespace:** `ParallelModel.Sdk.ML.ModelSelection`  
**Client:** `ParallelModelModelSelectionClient` via `ParallelModelClient.ModelSelectionClient`

## 1. Purpose and scope

Submit splitting, cross-validation, parameter search, threshold tuning and evaluation operations. Each request type defines its own algorithm parameters and input fields.

This document describes the supplied C# SDK snapshot, not a newly proposed server contract. It follows the verification-oriented structure of `Cluster-Specification.md`. The examples below are newly constructed from the source declarations; there were no separate JSON/job example files or server controllers in this module archive. The SDK root client supplied earlier was used to confirm client registration and shared transport behavior.

## 2. Client operations and REST routes

All paths below are relative to the configured **Core API** base URI. The base path is `api/v1/ml/model/{modelId}/model-selection/job`. The shared SDK attaches a bearer access token and the `X-ParallelModel-Region` header.

| SDK operation | HTTP | Relative route | Return type |
|---|---|---|---|
| `SendAsync` | POST | `api/v1/ml/model/{modelId}/model-selection/job/send` | `Task<ParallelModelModelSelectionSendResponseModel>` |
| `CancelAsync` | POST | `api/v1/ml/model/{modelId}/model-selection/job/{jobId}/cancel` | `Task<ParallelModelModelSelectionCancelResponseModel>` |
| `StatusAsync` | GET | `api/v1/ml/model/{modelId}/model-selection/job/{jobId}/status` | `Task<ParallelModelModelSelectionStatusResponseModel>` |
| `LogAsync` | GET | `api/v1/ml/model/{modelId}/model-selection/job/{jobId}/log` | `Task<IReadOnlyList<ParallelModelModelSelectionLogResponseModel>>` |
| `ResultAsync` | GET | `api/v1/ml/model/{modelId}/model-selection/job/{jobId}/result` | `Task<ParallelModelModelSelectionResultResponseModel>` |
| `ExtractAsync` | POST | `api/v1/ml/model/{modelId}/model-selection/job/{jobId}/artifact/extract` | `Task<ParallelModelModelSelectionExtractResponseModel>` |
| `DownloadBytesAsync` | GET | `api/v1/ml/model/{modelId}/model-selection/job/{jobId}/artifact/{blobId}/download` | `Task<byte[]>` |

### Method signatures

```csharp
public async Task<ParallelModelModelSelectionSendResponseModel> SendAsync<TRequest>(
    Guid modelId,
    TRequest request,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
    where TRequest : class, IParallelModelModelSelectionSendRequest;
public async Task<ParallelModelModelSelectionCancelResponseModel> CancelAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelModelSelectionStatusResponseModel> StatusAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<IReadOnlyList<ParallelModelModelSelectionLogResponseModel>> LogAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelModelSelectionResultResponseModel> ResultAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    string inputEncryptionKey,
    string eventType = "model_selection_blob_uploaded",
    string fileName = "result.json",
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelModelSelectionExtractResponseModel> ExtractAsync(
    Guid modelId,
    Guid jobId,
    string fileName,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    string eventType = "model_selection_blob_uploaded",
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<byte[]> DownloadBytesAsync(
    Guid modelId,
    Guid jobId,
    Guid blobId,
    string computeSize,
    string inputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
```

### Headers and input arity

| Operation | Compute size | Input1 key | Input2 key | Output1 key |
|---|---|---|---|---|
| Send | Required | Input data key | — | Output key |
| Cancel / status / log | Required | — | — | — |
| Result | Required | Artifact input key | — | — |
| Extract | Required | Source artifact key | — | Extracted output key |
| Download | Required | Download blob key | — | — |

Exact header names declared by the client:

- `X-ParallelModel-Compute-Size`
- `X-ParallelModel-Encryption-Key-Input1`
- `X-ParallelModel-Encryption-Key-Output1`

Encryption keys passed through header parameters must be non-empty valid Base64 strings that decode to exactly 32 bytes. Treat keys as secrets and do not log them.
Compute size is required and trimmed before sending. The client does not enumerate allowed compute-size values.

### Result, extraction and download defaults

- Result: `eventType = "model_selection_blob_uploaded"`, `fileName = "result.json"`.
- Extract: `eventType = "model_selection_blob_uploaded"`; the caller must supply `fileName`. Both query keys are camel-case.
- Download: caller supplies the artifact blob UUID and its encryption key; sends `Accept: */*`.

## 3. Request contracts and algorithm identifiers

The tables report the C# declarations: `required` is a C# initialization requirement, `[Required]` and other attributes are DataAnnotations, and nullable types are shown explicitly. An absent initializer is not a server default. The SDK does not recursively invoke DataAnnotations validation in `SendAsync`.

| Request class | Discriminator value from validation |
|---|---|
| `CheckCvJobSendRequestModel` | `check_cv` |
| `CrossValPredictJobSendRequestModel` | `cross_val_predict` |
| `CrossValScoreJobSendRequestModel` | `cross_val_score` |
| `CrossValidateJobSendRequestModel` | `cross_validate` |
| `FixedThresholdClassifierJobSendRequestModel` | `FixedThresholdClassifier` |
| `GridSearchCVJobSendRequestModel` | `GridSearchCV` |
| `GroupKFoldJobSendRequestModel` | `GroupKFold` |
| `GroupShuffleSplitJobSendRequestModel` | `GroupShuffleSplit` |
| `HalvingGridSearchCVJobSendRequestModel` | `HalvingGridSearchCV` |
| `HalvingRandomSearchCVJobSendRequestModel` | `HalvingRandomSearchCV` |
| `KFoldJobSendRequestModel` | `KFold` |
| `LearningCurveDisplayJobSendRequestModel` | `LearningCurveDisplay` |
| `LearningCurveJobSendRequestModel` | `learning_curve` |
| `LeaveOneGroupOutJobSendRequestModel` | `LeaveOneGroupOut` |
| `LeaveOneOutJobSendRequestModel` | `LeaveOneOut` |
| `LeavePGroupsOutJobSendRequestModel` | `LeavePGroupsOut` |
| `LeavePOutJobSendRequestModel` | `LeavePOut` |
| `ParameterGridJobSendRequestModel` | `ParameterGrid` |
| `ParameterSamplerJobSendRequestModel` | `ParameterSampler` |
| `PermutationTestScoreJobSendRequestModel` | `permutation_test_score` |
| `PredefinedSplitJobSendRequestModel` | `PredefinedSplit` |
| `RandomizedSearchCVJobSendRequestModel` | `RandomizedSearchCV` |
| `RepeatedKFoldJobSendRequestModel` | `RepeatedKFold` |
| `RepeatedStratifiedKFoldJobSendRequestModel` | `RepeatedStratifiedKFold` |
| `ShuffleSplitJobSendRequestModel` | `ShuffleSplit` |
| `StratifiedGroupKFoldJobSendRequestModel` | `StratifiedGroupKFold` |
| `StratifiedKFoldJobSendRequestModel` | `StratifiedKFold` |
| `StratifiedShuffleSplitJobSendRequestModel` | `StratifiedShuffleSplit` |
| `TimeSeriesSplitJobSendRequestModel` | `TimeSeriesSplit` |
| `TrainTestSplitJobSendRequestModel` | `train_test_split` |
| `TunedThresholdClassifierCVJobSendRequestModel` | `TunedThresholdClassifierCV` |
| `ValidationCurveDisplayJobSendRequestModel` | `ValidationCurveDisplay` |
| `ValidationCurveJobSendRequestModel` | `validation_curve` |

**Total concrete job request classes:** 33.

## 4. Example request and C# invocation

**Illustrative only:** replace the UUIDs, column names, file paths and keys with values from your actual model and input artifacts. The example is shaped to the SDK request contract; algorithm compatibility and runtime behavior are not tested.

Request type: `TrainTestSplitJobSendRequestModel`.

```json
{
  "input": {
    "input_blob_id": "22222222-2222-4222-8222-222222222222",
    "feature_columns": [
      "feature_1",
      "feature_2"
    ],
    "file_format": "csv",
    "algorithm_type": "train_test_split",
    "algorithm_params": {
      "test_size": 0.2,
      "random_state": 42,
      "shuffle": true,
      "stratify": false
    },
    "evaluation": {
      "test_size": 0.2,
      "random_state": 42,
      "shuffle": true,
      "stratify": false
    },
    "generate_graphs": false,
    "target_column": "target"
  },
  "output": {
    "name": "modelselection-example",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": []
  },
  "request_timeout_seconds": 300
}
```

The example JSON can be stored as `request.json`. With an already authenticated/configured `ParallelModelClient client` and a valid `Guid modelId`:

```csharp
using System.Text.Json;
using ParallelModel.Sdk.ML.ModelSelection.Models.Requests;
 
TrainTestSplitJobSendRequestModel request =
    JsonSerializer.Deserialize<TrainTestSplitJobSendRequestModel>(
        await File.ReadAllTextAsync("request.json"))
    ?? throw new InvalidOperationException("Request JSON is null.");

ParallelModelModelSelectionSendResponseModel response = await client.ModelSelectionClient.SendAsync(
    modelId, request, computeSize, inputEncryptionKey, outputEncryptionKey);
```

The variables for compute size and encryption keys are supplied by the caller, not embedded in the example.

### Job lifecycle

1. Submit a request and retain the returned job identifier (for raw JSON responses, inspect the actual payload shape first).
2. Query `StatusAsync` and `LogAsync` with the same model, job and compute size. Apply a bounded polling interval and cancellation token in the caller; these methods do not poll automatically.
3. After the service reports successful completion, retrieve `ResultAsync` with the correct artifact input key.
4. Select an actual artifact path from the result or logs; do not assume a filename exists simply because it is common in another module.
5. Call `ExtractAsync` with source and output keys if a new extracted blob is needed. Use its uploaded blob identifier when available.
6. Download bytes with the key that belongs to the blob being downloaded. Cancellation is a separate API request via `CancelAsync`.


## 5. Complete request field reference

Each declaration below is grouped by source file and model class. Empty parameter classes serialize as empty objects when instantiated.

### `CheckCvJobSendRequestModel`

Source: `Models/Requests/CheckCvJobSendRequestModel.cs`.

#### `CheckCvJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `CheckCvInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `CheckCvInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `CheckCvAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `CheckCvAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `classifier` | `Classifier`: `bool` | C# `required` | Classifier. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only check_cv is supported.
- file_format must not be empty.


### `CrossValPredictJobSendRequestModel`

Source: `Models/Requests/CrossValPredictJobSendRequestModel.cs`.

#### `CrossValPredictJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `CrossValPredictInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `CrossValPredictInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `CrossValPredictAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `CrossValPredictAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `CrossValPredictAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `method` | `Method`: `string` | C# `required` | Method. See the declared type and validation. |

#### `CrossValPredictAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `CrossValPredictAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `CrossValPredictAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only cross_val_predict is supported.
- file_format must not be empty.


### `CrossValScoreJobSendRequestModel`

Source: `Models/Requests/CrossValScoreJobSendRequestModel.cs`.

#### `CrossValScoreJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `CrossValScoreInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `CrossValScoreInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `CrossValScoreAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `CrossValScoreAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `CrossValScoreAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |

#### `CrossValScoreAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `CrossValScoreAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `CrossValScoreAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only cross_val_score is supported.
- file_format must not be empty.


### `CrossValidateJobSendRequestModel`

Source: `Models/Requests/CrossValidateJobSendRequestModel.cs`.

#### `CrossValidateJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `CrossValidateInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `CrossValidateInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `CrossValidateAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `CrossValidateAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `CrossValidateAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |

#### `CrossValidateAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `CrossValidateAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `CrossValidateAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only cross_validate is supported.
- file_format must not be empty.


### `FixedThresholdClassifierJobSendRequestModel`

Source: `Models/Requests/FixedThresholdClassifierJobSendRequestModel.cs`.

#### `FixedThresholdClassifierJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `FixedThresholdClassifierInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `FixedThresholdClassifierInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `FixedThresholdClassifierAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `FixedThresholdClassifierAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `FixedThresholdClassifierAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `threshold` | `Threshold`: `double` | C# `required` | Threshold used by the operation |
| `response_method` | `ResponseMethod`: `string` | C# `required` | Response method. See the declared type and validation. |

#### `FixedThresholdClassifierAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `FixedThresholdClassifierAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `FixedThresholdClassifierAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only FixedThresholdClassifier is supported.
- file_format must not be empty.


### `GridSearchCVJobSendRequestModel`

Source: `Models/Requests/GridSearchCVJobSendRequestModel.cs`.

#### `GridSearchCVJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `GridSearchCVInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `GridSearchCVInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `GridSearchCVAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `GridSearchCVAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `GridSearchCVAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `param_grid` | `ParamGrid`: `GridSearchCVAlgorithmParamsParamGridModel` | C# `required` | Param grid. See the declared type and validation. |

#### `GridSearchCVAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `GridSearchCVAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `GridSearchCVAlgorithmParamsParamGridModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `C` | `C`: `List<double>` | C# `required` | C. See the declared type and validation. |

#### `GridSearchCVAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only GridSearchCV is supported.
- file_format must not be empty.


### `GroupKFoldJobSendRequestModel`

Source: `Models/Requests/GroupKFoldJobSendRequestModel.cs`.

#### `GroupKFoldJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `GroupKFoldInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `GroupKFoldInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `GroupKFoldAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `group_column` | `GroupColumn`: `string` | C# `required` | Group column. See the declared type and validation. |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `GroupKFoldAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_splits` | `NSplits`: `int` | C# `required` | N splits. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only GroupKFold is supported.
- file_format must not be empty.


### `GroupShuffleSplitJobSendRequestModel`

Source: `Models/Requests/GroupShuffleSplitJobSendRequestModel.cs`.

#### `GroupShuffleSplitJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `GroupShuffleSplitInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `GroupShuffleSplitInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `GroupShuffleSplitAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `group_column` | `GroupColumn`: `string` | C# `required` | Group column. See the declared type and validation. |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `GroupShuffleSplitAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_splits` | `NSplits`: `int` | C# `required` | N splits. See the declared type and validation. |
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only GroupShuffleSplit is supported.
- file_format must not be empty.


### `HalvingGridSearchCVJobSendRequestModel`

Source: `Models/Requests/HalvingGridSearchCVJobSendRequestModel.cs`.

#### `HalvingGridSearchCVJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `HalvingGridSearchCVInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `HalvingGridSearchCVInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `HalvingGridSearchCVAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `HalvingGridSearchCVAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `HalvingGridSearchCVAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `param_grid` | `ParamGrid`: `HalvingGridSearchCVAlgorithmParamsParamGridModel` | C# `required` | Param grid. See the declared type and validation. |

#### `HalvingGridSearchCVAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `HalvingGridSearchCVAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `HalvingGridSearchCVAlgorithmParamsParamGridModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `C` | `C`: `List<double>` | C# `required` | C. See the declared type and validation. |

#### `HalvingGridSearchCVAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only HalvingGridSearchCV is supported.
- file_format must not be empty.


### `HalvingRandomSearchCVJobSendRequestModel`

Source: `Models/Requests/HalvingRandomSearchCVJobSendRequestModel.cs`.

#### `HalvingRandomSearchCVJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `HalvingRandomSearchCVInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `HalvingRandomSearchCVInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `HalvingRandomSearchCVAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `HalvingRandomSearchCVAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `HalvingRandomSearchCVAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `param_distributions` | `ParamDistributions`: `HalvingRandomSearchCVAlgorithmParamsParamDistributionsModel` | C# `required` | Param distributions. See the declared type and validation. |
| `n_iter` | `NIter`: `int` | C# `required` | N iter. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `HalvingRandomSearchCVAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `HalvingRandomSearchCVAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `HalvingRandomSearchCVAlgorithmParamsParamDistributionsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `C` | `C`: `List<double>` | C# `required` | C. See the declared type and validation. |

#### `HalvingRandomSearchCVAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only HalvingRandomSearchCV is supported.
- file_format must not be empty.


### `IParallelModelModelSelectionSendRequest`

Source: `Models/Requests/IParallelModelModelSelectionSendRequest.cs`.

- `IParallelModelModelSelectionSendRequest`: no JSON-annotated auto-properties declared in this class.

Interface declaration:
```csharp
public interface IParallelModelModelSelectionSendRequest { }
```


### `KFoldJobSendRequestModel`

Source: `Models/Requests/KFoldJobSendRequestModel.cs`.

#### `KFoldJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `KFoldInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `KFoldInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `KFoldAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `KFoldAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_splits` | `NSplits`: `int` | C# `required` | N splits. See the declared type and validation. |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only KFold is supported.
- file_format must not be empty.


### `LearningCurveDisplayJobSendRequestModel`

Source: `Models/Requests/LearningCurveDisplayJobSendRequestModel.cs`.

#### `LearningCurveDisplayJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `LearningCurveDisplayInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `LearningCurveDisplayInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `LearningCurveDisplayAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `LearningCurveDisplayAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `LearningCurveDisplayAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `train_sizes` | `TrainSizes`: `List<double>` | C# `required` | Train sizes. See the declared type and validation. |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `LearningCurveDisplayAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `LearningCurveDisplayAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `LearningCurveDisplayAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only LearningCurveDisplay is supported.
- file_format must not be empty.


### `LearningCurveJobSendRequestModel`

Source: `Models/Requests/LearningCurveJobSendRequestModel.cs`.

#### `LearningCurveJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `LearningCurveInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `LearningCurveInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `LearningCurveAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `LearningCurveAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `LearningCurveAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `train_sizes` | `TrainSizes`: `List<double>` | C# `required` | Train sizes. See the declared type and validation. |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `LearningCurveAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `LearningCurveAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `LearningCurveAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only learning_curve is supported.
- file_format must not be empty.


### `LeaveOneGroupOutJobSendRequestModel`

Source: `Models/Requests/LeaveOneGroupOutJobSendRequestModel.cs`.

#### `LeaveOneGroupOutJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `LeaveOneGroupOutInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `LeaveOneGroupOutInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `LeaveOneGroupOutAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `group_column` | `GroupColumn`: `string` | C# `required` | Group column. See the declared type and validation. |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

- `LeaveOneGroupOutAlgorithmParamsModel`: no JSON-annotated auto-properties declared in this class.

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only LeaveOneGroupOut is supported.
- file_format must not be empty.


### `LeaveOneOutJobSendRequestModel`

Source: `Models/Requests/LeaveOneOutJobSendRequestModel.cs`.

#### `LeaveOneOutJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `LeaveOneOutInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `LeaveOneOutInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `LeaveOneOutAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

- `LeaveOneOutAlgorithmParamsModel`: no JSON-annotated auto-properties declared in this class.

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only LeaveOneOut is supported.
- file_format must not be empty.


### `LeavePGroupsOutJobSendRequestModel`

Source: `Models/Requests/LeavePGroupsOutJobSendRequestModel.cs`.

#### `LeavePGroupsOutJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `LeavePGroupsOutInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `LeavePGroupsOutInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `LeavePGroupsOutAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `group_column` | `GroupColumn`: `string` | C# `required` | Group column. See the declared type and validation. |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `LeavePGroupsOutAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_groups` | `NGroups`: `int` | C# `required` | N groups. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only LeavePGroupsOut is supported.
- file_format must not be empty.


### `LeavePOutJobSendRequestModel`

Source: `Models/Requests/LeavePOutJobSendRequestModel.cs`.

#### `LeavePOutJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `LeavePOutInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `LeavePOutInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `LeavePOutAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `LeavePOutAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `p` | `P`: `int` | C# `required` | P. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only LeavePOut is supported.
- file_format must not be empty.


### `ParallelModelModelSelectionOutputModel`

Source: `Models/Requests/ParallelModelModelSelectionOutputModel.cs`.

#### `ParallelModelModelSelectionOutputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `name` | `Name`: `string` | C# `required`; `Required` | Output name |
| `description` | `Description`: `string?` | Not C# `required` | Output description |
| `record_type` | `RecordType`: `string` | Not C# `required`; Default `"Generic"` | Storage record type |
| `access_tier` | `AccessTier`: `string` | Not C# `required`; Default `"Hot"` | Storage access tier |
| `tags` | `Tags`: `List<string>` | Not C# `required`; Default `[]` | Output tags |


### `ParameterGridJobSendRequestModel`

Source: `Models/Requests/ParameterGridJobSendRequestModel.cs`.

#### `ParameterGridJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `ParameterGridInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `ParameterGridInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `ParameterGridAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `object?` | Not C# `required` | Target/label column |

#### `ParameterGridAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `param_grid` | `ParamGrid`: `ParameterGridAlgorithmParamsParamGridModel` | C# `required` | Param grid. See the declared type and validation. |

#### `ParameterGridAlgorithmParamsParamGridModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `C` | `C`: `List<double>` | C# `required` | C. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only ParameterGrid is supported.
- file_format must not be empty.


### `ParameterSamplerJobSendRequestModel`

Source: `Models/Requests/ParameterSamplerJobSendRequestModel.cs`.

#### `ParameterSamplerJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `ParameterSamplerInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `ParameterSamplerInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `ParameterSamplerAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `object?` | Not C# `required` | Target/label column |

#### `ParameterSamplerAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `param_distributions` | `ParamDistributions`: `ParameterSamplerAlgorithmParamsParamDistributionsModel` | C# `required` | Param distributions. See the declared type and validation. |
| `n_iter` | `NIter`: `int` | C# `required` | N iter. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `ParameterSamplerAlgorithmParamsParamDistributionsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `C` | `C`: `List<double>` | C# `required` | C. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only ParameterSampler is supported.
- file_format must not be empty.


### `PermutationTestScoreJobSendRequestModel`

Source: `Models/Requests/PermutationTestScoreJobSendRequestModel.cs`.

#### `PermutationTestScoreJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `PermutationTestScoreInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `PermutationTestScoreInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `PermutationTestScoreAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `PermutationTestScoreAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `PermutationTestScoreAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `n_permutations` | `NPermutations`: `int` | C# `required` | N permutations. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `PermutationTestScoreAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `PermutationTestScoreAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `PermutationTestScoreAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only permutation_test_score is supported.
- file_format must not be empty.


### `PredefinedSplitJobSendRequestModel`

Source: `Models/Requests/PredefinedSplitJobSendRequestModel.cs`.

#### `PredefinedSplitJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `PredefinedSplitInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `PredefinedSplitInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `PredefinedSplitAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `fold_column` | `FoldColumn`: `string` | C# `required` | Fold column. See the declared type and validation. |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

- `PredefinedSplitAlgorithmParamsModel`: no JSON-annotated auto-properties declared in this class.

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only PredefinedSplit is supported.
- file_format must not be empty.


### `RandomizedSearchCVJobSendRequestModel`

Source: `Models/Requests/RandomizedSearchCVJobSendRequestModel.cs`.

#### `RandomizedSearchCVJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `RandomizedSearchCVInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `RandomizedSearchCVInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `RandomizedSearchCVAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `RandomizedSearchCVAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `RandomizedSearchCVAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `param_distributions` | `ParamDistributions`: `RandomizedSearchCVAlgorithmParamsParamDistributionsModel` | C# `required` | Param distributions. See the declared type and validation. |
| `n_iter` | `NIter`: `int` | C# `required` | N iter. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `RandomizedSearchCVAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `RandomizedSearchCVAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `RandomizedSearchCVAlgorithmParamsParamDistributionsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `C` | `C`: `List<double>` | C# `required` | C. See the declared type and validation. |

#### `RandomizedSearchCVAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only RandomizedSearchCV is supported.
- file_format must not be empty.


### `RepeatedKFoldJobSendRequestModel`

Source: `Models/Requests/RepeatedKFoldJobSendRequestModel.cs`.

#### `RepeatedKFoldJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `RepeatedKFoldInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `RepeatedKFoldInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `RepeatedKFoldAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `RepeatedKFoldAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_splits` | `NSplits`: `int` | C# `required` | N splits. See the declared type and validation. |
| `n_repeats` | `NRepeats`: `int` | C# `required` | N repeats. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only RepeatedKFold is supported.
- file_format must not be empty.


### `RepeatedStratifiedKFoldJobSendRequestModel`

Source: `Models/Requests/RepeatedStratifiedKFoldJobSendRequestModel.cs`.

#### `RepeatedStratifiedKFoldJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `RepeatedStratifiedKFoldInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `RepeatedStratifiedKFoldInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `RepeatedStratifiedKFoldAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `RepeatedStratifiedKFoldAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_splits` | `NSplits`: `int` | C# `required` | N splits. See the declared type and validation. |
| `n_repeats` | `NRepeats`: `int` | C# `required` | N repeats. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only RepeatedStratifiedKFold is supported.
- file_format must not be empty.


### `ShuffleSplitJobSendRequestModel`

Source: `Models/Requests/ShuffleSplitJobSendRequestModel.cs`.

#### `ShuffleSplitJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `ShuffleSplitInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `ShuffleSplitInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `ShuffleSplitAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `ShuffleSplitAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_splits` | `NSplits`: `int` | C# `required` | N splits. See the declared type and validation. |
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only ShuffleSplit is supported.
- file_format must not be empty.


### `StratifiedGroupKFoldJobSendRequestModel`

Source: `Models/Requests/StratifiedGroupKFoldJobSendRequestModel.cs`.

#### `StratifiedGroupKFoldJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `StratifiedGroupKFoldInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `StratifiedGroupKFoldInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `StratifiedGroupKFoldAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `group_column` | `GroupColumn`: `string` | C# `required` | Group column. See the declared type and validation. |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `StratifiedGroupKFoldAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_splits` | `NSplits`: `int` | C# `required` | N splits. See the declared type and validation. |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only StratifiedGroupKFold is supported.
- file_format must not be empty.


### `StratifiedKFoldJobSendRequestModel`

Source: `Models/Requests/StratifiedKFoldJobSendRequestModel.cs`.

#### `StratifiedKFoldJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `StratifiedKFoldInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `StratifiedKFoldInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `StratifiedKFoldAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `StratifiedKFoldAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_splits` | `NSplits`: `int` | C# `required` | N splits. See the declared type and validation. |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only StratifiedKFold is supported.
- file_format must not be empty.


### `StratifiedShuffleSplitJobSendRequestModel`

Source: `Models/Requests/StratifiedShuffleSplitJobSendRequestModel.cs`.

#### `StratifiedShuffleSplitJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `StratifiedShuffleSplitInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `StratifiedShuffleSplitInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `StratifiedShuffleSplitAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `StratifiedShuffleSplitAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_splits` | `NSplits`: `int` | C# `required` | N splits. See the declared type and validation. |
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only StratifiedShuffleSplit is supported.
- file_format must not be empty.


### `TimeSeriesSplitJobSendRequestModel`

Source: `Models/Requests/TimeSeriesSplitJobSendRequestModel.cs`.

#### `TimeSeriesSplitJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `TimeSeriesSplitInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `TimeSeriesSplitInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `TimeSeriesSplitAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `TimeSeriesSplitAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_splits` | `NSplits`: `int` | C# `required` | N splits. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only TimeSeriesSplit is supported.
- file_format must not be empty.


### `TrainTestSplitJobSendRequestModel`

Source: `Models/Requests/TrainTestSplitJobSendRequestModel.cs`.

#### `TrainTestSplitJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `TrainTestSplitInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `TrainTestSplitInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `TrainTestSplitAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `TrainTestSplitInputEvaluationModel` | C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `TrainTestSplitAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

#### `TrainTestSplitInputEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only train_test_split is supported.
- file_format must not be empty.


### `TunedThresholdClassifierCVJobSendRequestModel`

Source: `Models/Requests/TunedThresholdClassifierCVJobSendRequestModel.cs`.

#### `TunedThresholdClassifierCVJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `TunedThresholdClassifierCVInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `TunedThresholdClassifierCVInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `TunedThresholdClassifierCVAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `TunedThresholdClassifierCVAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `TunedThresholdClassifierCVAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `thresholds` | `Thresholds`: `int` | C# `required` | Thresholds. See the declared type and validation. |
| `store_cv_results` | `StoreCvResults`: `bool` | C# `required` | Store cv results. See the declared type and validation. |
| `response_method` | `ResponseMethod`: `string` | C# `required` | Response method. See the declared type and validation. |

#### `TunedThresholdClassifierCVAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `TunedThresholdClassifierCVAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `TunedThresholdClassifierCVAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only TunedThresholdClassifierCV is supported.
- file_format must not be empty.


### `ValidationCurveDisplayJobSendRequestModel`

Source: `Models/Requests/ValidationCurveDisplayJobSendRequestModel.cs`.

#### `ValidationCurveDisplayJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `ValidationCurveDisplayInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `ValidationCurveDisplayInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `ValidationCurveDisplayAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `ValidationCurveDisplayAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `ValidationCurveDisplayAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `param_name` | `ParamName`: `string` | C# `required` | Param name. See the declared type and validation. |
| `param_range` | `ParamRange`: `List<double>` | C# `required` | Param range. See the declared type and validation. |

#### `ValidationCurveDisplayAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `ValidationCurveDisplayAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `ValidationCurveDisplayAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only ValidationCurveDisplay is supported.
- file_format must not be empty.


### `ValidationCurveJobSendRequestModel`

Source: `Models/Requests/ValidationCurveJobSendRequestModel.cs`.

#### `ValidationCurveJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `ValidationCurveInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelModelSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `ValidationCurveInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `ValidationCurveAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `object?` | Not C# `required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `ValidationCurveAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `ValidationCurveAlgorithmParamsEstimatorModel` | C# `required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int` | C# `required` | N jobs. See the declared type and validation. |
| `param_name` | `ParamName`: `string` | C# `required` | Param name. See the declared type and validation. |
| `param_range` | `ParamRange`: `List<double>` | C# `required` | Param range. See the declared type and validation. |

#### `ValidationCurveAlgorithmParamsEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required` | Type. See the declared type and validation. |
| `params` | `Params`: `ValidationCurveAlgorithmParamsEstimatorModelParamsModel` | C# `required` | Params. See the declared type and validation. |

#### `ValidationCurveAlgorithmParamsEstimatorModelParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only validation_curve is supported.
- file_format must not be empty.


## 6. Response models and decoding


### `ParallelModelModelSelectionCancelResponseModel`

Source: `Models/ParallelModelModelSelectionCancelResponseModel.cs`.

#### `Success`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `start_time` | `StartTime`: `DateTimeOffset` | — | Operation start timestamp |
| `end_time` | `EndTime`: `DateTimeOffset` | — | Operation end timestamp |
| `elapsed_milliseconds` | `ElapsedMilliseconds`: `double` | — | Elapsed time in milliseconds |
| `job_id` | `JobId`: `Guid` | — | Job identifier |
| `status` | `Status`: `string` | Default `string.Empty` | Status value returned by API |
| `topic` | `Topic`: `string` | Default `string.Empty` | Messaging topic |
| `subscription` | `Subscription`: `string` | Default `string.Empty` | Messaging subscription |

#### `Error`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `status_code` | `StatusCode`: `int` | — | Status code. See the declared type and validation. |
| `ok` | `Ok`: `bool` | — | Ok. See the declared type and validation. |
| `error_code` | `ErrorCode`: `string?` | — | Error code |
| `detail` | `Detail`: `string` | Default `string.Empty` | Error details |
| `trace_id` | `TraceId`: `string?` | — | Diagnostic trace identifier |

**Decoding checks / errors declared in source**

- `"The cancel response must be a JSON object."`
- `"'response' must be a JSON object."`
- `"'data' must be a JSON object."`
- `"JSON does not match a model selection cancel success or error response."`
- `$"Could not deserialize {typeof(T).Name} response."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.


### `ParallelModelModelSelectionExtractResponseModel`

Source: `Models/ParallelModelModelSelectionExtractResponseModel.cs`.

#### `ParallelModelModelSelectionExtractResponseModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `start_time` | `StartTime`: `DateTimeOffset` | — | Operation start timestamp |
| `end_time` | `EndTime`: `DateTimeOffset` | — | Operation end timestamp |
| `elapsed_milliseconds` | `ElapsedMilliseconds`: `double` | — | Elapsed time in milliseconds |
| `status` | `Status`: `string` | Default `string.Empty` | Status value returned by API |
| `model_id` | `ModelId`: `Guid` | — | Model identifier |
| `source_blob_id` | `SourceBlobId`: `Guid` | — | Source archive/blob identifier |
| `uploaded_blob_id` | `UploadedBlobId`: `Guid` | — | Newly uploaded extracted blob identifier |
| `filename` | `Filename`: `string` | Default `string.Empty` | Extracted file name |
| `source_path` | `SourcePath`: `string` | Default `string.Empty` | Path in source artifact |
| `source_format` | `SourceFormat`: `string` | Default `string.Empty` | Source format |
| `size_bytes` | `SizeBytes`: `long` | — | Size in bytes |
| `upload_status_code` | `UploadStatusCode`: `int` | — | Upload status code |

**Decoding checks / errors declared in source**

- `"ModelSelection extract response JSON was null."`
- `"Expected a model selection extract response JSON object."`


### `ParallelModelModelSelectionLogResponseModel`

Source: `Models/ParallelModelModelSelectionLogResponseModel.cs`.

#### `ParallelModelModelSelectionLogResponseModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `timestamp` | `Timestamp`: `DateTimeOffset` | — | Log entry timestamp |
| `log` | `Log`: `JsonElement` | — | Log entry contents |

**Decoding checks / errors declared in source**

- `"Job log response must contain a JSON array."`
- `$"Log entry [{index}] has an invalid or missing timestamp."`
- `$"Log entry [{index}] is missing log."`
- `$"Log entry [{index}] log must be a JSON object."`
- `$"Log entry [{index}] log must be a JSON object or an encoded JSON object string."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelModelSelectionResultResponseModel`

Source: `Models/ParallelModelModelSelectionResultResponseModel.cs`.

#### `ParallelModelModelSelectionResultResponseModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `jobId` | `JobId`: `Guid` | — | Job identifier (camel-case wire name) |
| `execution` | `Execution`: `ParallelModelModelSelectionResultExecutionModel` | Default `new()` | Execution. See the declared type and validation. |
| `algorithm_type` | `AlgorithmType`: `string` | Default `string.Empty` | Algorithm discriminator |
| `stats` | `Stats`: `ParallelModelModelSelectionResultStatsModel` | Default `new()` | Reported statistics |
| `effective_params` | `EffectiveParams`: `ParallelModelModelSelectionResultEffectiveParamsModel` | Default `new()` | Effective parameter values |
| `learned` | `Learned`: `ParallelModelModelSelectionResultLearnedModel` | Default `new()` | Learned. See the declared type and validation. |
| `warnings` | `Warnings`: `List<JsonElement>` | Default `new()` | Reported warnings |
| `runtime` | `Runtime`: `ParallelModelModelSelectionResultRuntimeModel` | Default `new()` | Runtime information |
| `artifact_format` | `ArtifactFormat`: `string` | Default `string.Empty` | Reported artifact format |
| `artifact_archive` | `ArtifactArchive`: `string` | Default `string.Empty` | Reported artifact archive |
| `artifact_files` | `ArtifactFiles`: `List<string>` | Default `new()` | Artifact file paths reported by the response |

#### `ParallelModelModelSelectionResultExecutionModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `executionName` | `ExecutionName`: `string` | Default `string.Empty` | Executionname. See the declared type and validation. |
| `jobName` | `JobName`: `string` | Default `string.Empty` | Jobname. See the declared type and validation. |
| `container` | `Container`: `ParallelModelModelSelectionResultContainerModel` | Default `new()` | Container. See the declared type and validation. |

#### `ParallelModelModelSelectionResultContainerModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `hostname` | `Hostname`: `string` | Default `string.Empty` | Hostname. See the declared type and validation. |
| `replicaName` | `ReplicaName`: `string` | Default `string.Empty` | Replicaname. See the declared type and validation. |
| `processId` | `ProcessId`: `int` | — | Processid. See the declared type and validation. |

#### `ParallelModelModelSelectionResultStatsModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `row_count` | `RowCount`: `int` | — | Row count. See the declared type and validation. |
| `column_count` | `ColumnCount`: `int` | — | Column count. See the declared type and validation. |
| `feature_count` | `FeatureCount`: `int` | — | Feature count. See the declared type and validation. |
| `training_row_count` | `TrainingRowCount`: `int` | — | Training row count. See the declared type and validation. |
| `test_row_count` | `TestRowCount`: `int` | — | Test row count. See the declared type and validation. |
| `feature_columns` | `FeatureColumns`: `List<string>` | Default `new()` | Feature column names |
| `target_columns` | `TargetColumns`: `List<string>` | Default `new()` | Target columns. See the declared type and validation. |
| `file_format` | `FileFormat`: `string` | Default `string.Empty` | Input data file format |
| `task_type` | `TaskType`: `string` | Default `string.Empty` | Task type. See the declared type and validation. |
| `metrics` | `Metrics`: `ParallelModelModelSelectionResultMetricsModel` | Default `new()` | Metrics. See the declared type and validation. |

#### `ParallelModelModelSelectionResultMetricsModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `artifact_count` | `ArtifactCount`: `int` | — | Artifact count. See the declared type and validation. |

#### `ParallelModelModelSelectionResultEffectiveParamsModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `ParallelModelModelSelectionResultEstimatorModel?` | — | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int?` | — | Cv. See the declared type and validation. |
| `n_jobs` | `NJobs`: `int?` | — | N jobs. See the declared type and validation. |
| `param_name` | `ParamName`: `string?` | — | Param name. See the declared type and validation. |
| `param_range` | `ParamRange`: `List<double>?` | — | Param range. See the declared type and validation. |
| `classifier` | `Classifier`: `bool?` | — | Classifier. See the declared type and validation. |
| `method` | `Method`: `string?` | — | Method. See the declared type and validation. |
| `threshold` | `Threshold`: `double?` | — | Threshold used by the operation |
| `response_method` | `ResponseMethod`: `string?` | — | Response method. See the declared type and validation. |
| `param_grid` | `ParamGrid`: `Dictionary<string, JsonElement>?` | — | Param grid. See the declared type and validation. |
| `param_distributions` | `ParamDistributions`: `Dictionary<string, JsonElement>?` | — | Param distributions. See the declared type and validation. |
| `n_iter` | `NIter`: `int?` | — | N iter. See the declared type and validation. |
| `random_state` | `RandomState`: `int?` | — | Random seed |
| `n_splits` | `NSplits`: `int?` | — | N splits. See the declared type and validation. |
| `shuffle` | `Shuffle`: `bool?` | — | Whether to shuffle data |
| `train_sizes` | `TrainSizes`: `List<double>?` | — | Train sizes. See the declared type and validation. |
| `p` | `P`: `int?` | — | P. See the declared type and validation. |
| `n_permutations` | `NPermutations`: `int?` | — | N permutations. See the declared type and validation. |
| `n_repeats` | `NRepeats`: `int?` | — | N repeats. See the declared type and validation. |
| `test_size` | `TestSize`: `double?` | — | Test partition size |
| `stratify` | `Stratify`: `bool?` | — | Stratification setting |
| `thresholds` | `Thresholds`: `int?` | — | Thresholds. See the declared type and validation. |
| `store_cv_results` | `StoreCvResults`: `bool?` | — | Store cv results. See the declared type and validation. |

#### `ParallelModelModelSelectionResultEstimatorModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `type` | `Type`: `string` | Default `string.Empty` | Type. See the declared type and validation. |
| `params` | `Params`: `Dictionary<string, JsonElement>` | Default `new()` | Params. See the declared type and validation. |

#### `ParallelModelModelSelectionResultLearnedModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `string?` | — | Estimator. See the declared type and validation. |
| `mean_validation_scores` | `MeanValidationScores`: `List<double>?` | — | Mean validation scores. See the declared type and validation. |
| `fold_count` | `FoldCount`: `int?` | — | Fold count. See the declared type and validation. |
| `fold_sizes` | `FoldSizes`: `List<ParallelModelModelSelectionResultFoldSizeModel>?` | — | Fold sizes. See the declared type and validation. |
| `fit_time` | `FitTime`: `double?` | — | Fit time. See the declared type and validation. |
| `score_time` | `ScoreTime`: `double?` | — | Score time. See the declared type and validation. |
| `test_score` | `TestScore`: `double?` | — | Test score. See the declared type and validation. |
| `prediction_count` | `PredictionCount`: `int?` | — | Prediction count. See the declared type and validation. |
| `scores` | `Scores`: `List<double>?` | — | Scores. See the declared type and validation. |
| `mean_score` | `MeanScore`: `double?` | — | Mean score. See the declared type and validation. |
| `std_score` | `StdScore`: `double?` | — | Std score. See the declared type and validation. |
| `threshold` | `Threshold`: `double?` | — | Threshold used by the operation |
| `best_score` | `BestScore`: `double?` | — | Best score. See the declared type and validation. |
| `best_index` | `BestIndex`: `int?` | — | Best index. See the declared type and validation. |
| `best_params` | `BestParams`: `Dictionary<string, JsonElement>?` | — | Best params. See the declared type and validation. |
| `best_estimator` | `BestEstimator`: `string?` | — | Best estimator. See the declared type and validation. |
| `train_sizes` | `TrainSizes`: `List<int>?` | — | Train sizes. See the declared type and validation. |
| `candidate_count` | `CandidateCount`: `int?` | — | Candidate count. See the declared type and validation. |
| `score` | `Score`: `double?` | — | Score. See the declared type and validation. |
| `p_value` | `PValue`: `double?` | — | P value. See the declared type and validation. |

#### `ParallelModelModelSelectionResultFoldSizeModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `train` | `Train`: `int` | — | Train. See the declared type and validation. |
| `test` | `Test`: `int` | — | Test. See the declared type and validation. |

#### `ParallelModelModelSelectionResultRuntimeModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `captured_at_utc` | `CapturedAtUtc`: `DateTimeOffset` | — | Captured at utc. See the declared type and validation. |
| `python` | `Python`: `ParallelModelModelSelectionResultPythonModel` | Default `new()` | Python. See the declared type and validation. |
| `packages` | `Packages`: `Dictionary<string, string>` | Default `new()` | Packages. See the declared type and validation. |
| `environment` | `Environment`: `ParallelModelModelSelectionResultEnvironmentModel` | Default `new()` | Environment. See the declared type and validation. |

#### `ParallelModelModelSelectionResultPythonModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `version` | `Version`: `string` | Default `string.Empty` | Version. See the declared type and validation. |
| `implementation` | `Implementation`: `string` | Default `string.Empty` | Implementation. See the declared type and validation. |

#### `ParallelModelModelSelectionResultEnvironmentModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `os` | `Os`: `string` | Default `string.Empty` | Os. See the declared type and validation. |
| `os_release` | `OsRelease`: `string` | Default `string.Empty` | Os release. See the declared type and validation. |
| `architecture` | `Architecture`: `string` | Default `string.Empty` | Architecture. See the declared type and validation. |
| `region` | `Region`: `string` | Default `string.Empty` | Region. See the declared type and validation. |

**Decoding checks / errors declared in source**

- `"Model-selection result response must be a JSON object."`
- `"Model-selection result response is missing jobId, algorithm_type, or artifact_files."`
- `"Model-selection result response was null."`

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelModelSelectionSendResponseModel`

Source: `Models/ParallelModelModelSelectionSendResponseModel.cs`.

#### `ParallelModelModelSelectionSendResponseModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `start_time` | `StartTime`: `DateTimeOffset` | — | Operation start timestamp |
| `end_time` | `EndTime`: `DateTimeOffset` | — | Operation end timestamp |
| `elapsed_milliseconds` | `ElapsedMilliseconds`: `double` | — | Elapsed time in milliseconds |
| `status` | `Status`: `string?` | — | Status value returned by API |
| `job_id` | `JobId`: `Guid` | — | Job identifier |
| `topic` | `Topic`: `string?` | — | Messaging topic |
| `subscription` | `Subscription`: `string?` | — | Messaging subscription |
| `send_request_model` | `SendRequestModel`: `JsonElement?` | — | Echoed send request information |

**Decoding checks / errors declared in source**

- `"Model-selection send response must be a JSON object."`
- `"Model-selection send response is missing job_id or status."`
- `"Model-selection send response could not be deserialized."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelModelSelectionStatusResponseModel`

Source: `Models/ParallelModelModelSelectionStatusResponseModel.cs`.

#### `Success`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `start_time` | `StartTime`: `DateTimeOffset` | — | Operation start timestamp |
| `end_time` | `EndTime`: `DateTimeOffset` | — | Operation end timestamp |
| `elapsed_milliseconds` | `ElapsedMilliseconds`: `double` | — | Elapsed time in milliseconds |
| `job_id` | `JobId`: `Guid` | — | Job identifier |
| `status` | `Status`: `string` | Default `string.Empty` | Status value returned by API |
| `topic` | `Topic`: `string` | Default `string.Empty` | Messaging topic |
| `subscription` | `Subscription`: `string` | Default `string.Empty` | Messaging subscription |
| `dead_letter_reason` | `DeadLetterReason`: `string?` | — | Dead-letter reason |
| `dead_letter_error_description` | `DeadLetterErrorDescription`: `string?` | — | Dead-letter error description |

#### `Error`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `status_code` | `StatusCode`: `int` | — | Status code. See the declared type and validation. |
| `ok` | `Ok`: `bool` | — | Ok. See the declared type and validation. |
| `error_code` | `ErrorCode`: `string?` | — | Error code |
| `detail` | `Detail`: `string` | Default `string.Empty` | Error details |
| `trace_id` | `TraceId`: `string?` | — | Diagnostic trace identifier |

**Decoding checks / errors declared in source**

- `"The status response must be a JSON object."`
- `"'response' must be a JSON object."`
- `"'data' must be a JSON object."`
- `"JSON does not match a model selection status success or error response."`
- `$"Could not deserialize {typeof(T).Name} response."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.


## 7. Client-side validation and transport

- Non-empty model UUIDs are checked before constructing routes. Job and blob UUIDs are checked where used.
- Null send requests are rejected by `ArgumentNullException.ThrowIfNull`.
- Encryption key errors and invalid required route/query values raise `ParallelModelConfigurationException`.
- The shared client applies a linked HTTP timeout and caller cancellation token; this is separate from the request payload timeout.
- The shared transport attaches authentication, may refresh once on HTTP 401 if configured, and raises API errors for unsuccessful HTTP responses before the module receives a success payload.
- Malformed response JSON may raise `JsonException` or `ParallelModelResponseDecodeException`, depending on the parser.
- The request DTO validation messages listed above describe model validation, not automatic enforcement by the send method.

## 8. Verification and limitations

- Reviewed `ModelSelection(4).zip` and its 42 C# files; source paths and declarations are listed in the references above.
- REST routes, method signatures, header names, return types and field attributes were extracted from the provided SDK source. Across the source files, 665 JSON-annotated property declarations were identified.
- The representative request was statically checked for declared JSON field names and presence of C# `required` fields; it is generated from the contract; no original controller or job/send example JSON was present in this module archive, so controller parity and original example parity cannot be asserted.
- No server calls, compilation, integration tests, artifact-content checks or algorithm execution were performed.
- This documentation does not modify the SDK source files or archives.
