# FeatureSelection SDK specification

**Module:** Feature selection  
**Source archive:** `FeatureSelection` (26 C# files)  
**Namespace:** `ParallelModel.Sdk.ML.FeatureSelection`  
**Client:** `ParallelModelFeatureSelectionClient` via `ParallelModelClient.FeatureSelectionClient`

## 1. Purpose and scope

Submit feature scoring, filtering or estimator-based selection on a source blob. Target requirements and estimator configuration vary by algorithm.

This document describes the supplied C# SDK snapshot, not a newly proposed server contract. It follows the verification-oriented structure of `Cluster-Specification.md`. The examples below are newly constructed from the source declarations; there were no separate JSON/job example files or server controllers in this module archive. The SDK root client supplied earlier was used to confirm client registration and shared transport behavior.

## 2. Client operations and REST routes

All paths below are relative to the configured **Core API** base URI. The base path is `api/v1/ml/model/{modelId}/feature-selection/job`. The shared SDK attaches a bearer access token and the `X-ParallelModel-Region` header.

| SDK operation | HTTP | Relative route | Return type |
|---|---|---|---|
| `SendAsync` | POST | `api/v1/ml/model/{modelId}/feature-selection/job/send` | `Task<ParallelModelFeatureSelectionSendResponseModel>` |
| `CancelAsync` | POST | `api/v1/ml/model/{modelId}/feature-selection/job/{jobId}/cancel` | `Task<ParallelModelFeatureSelectionCancelResponseModel>` |
| `StatusAsync` | GET | `api/v1/ml/model/{modelId}/feature-selection/job/{jobId}/status` | `Task<ParallelModelFeatureSelectionStatusResponseModel>` |
| `LogAsync` | GET | `api/v1/ml/model/{modelId}/feature-selection/job/{jobId}/log` | `Task<IReadOnlyList<ParallelModelFeatureSelectionLogResponseModel>>` |
| `ResultAsync` | GET | `api/v1/ml/model/{modelId}/feature-selection/job/{jobId}/result` | `Task<ParallelModelFeatureSelectionResultResponseModel>` |
| `ExtractAsync` | POST | `api/v1/ml/model/{modelId}/feature-selection/job/{jobId}/artifact/extract` | `Task<ParallelModelFeatureSelectionExtractResponseModel>` |
| `DownloadBytesAsync` | GET | `api/v1/ml/model/{modelId}/feature-selection/job/{jobId}/artifact/{blobId}/download` | `Task<byte[]>` |

### Method signatures

```csharp
public async Task<ParallelModelFeatureSelectionSendResponseModel> SendAsync<TRequest>(
    Guid modelId,
    TRequest request,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
    where TRequest : class, IParallelModelFeatureSelectionSendRequest;
public async Task<ParallelModelFeatureSelectionCancelResponseModel> CancelAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelFeatureSelectionStatusResponseModel> StatusAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<IReadOnlyList<ParallelModelFeatureSelectionLogResponseModel>> LogAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelFeatureSelectionResultResponseModel> ResultAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    string inputEncryptionKey,
    string eventType = "feature_selection_blob_uploaded",
    string fileName = "result.json",
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelFeatureSelectionExtractResponseModel> ExtractAsync(
    Guid modelId,
    Guid jobId,
    string fileName,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    string eventType = "feature_selection_blob_uploaded",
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

- Result: `eventType = "feature_selection_blob_uploaded"`, `fileName = "result.json"`.
- Extract: `eventType = "feature_selection_blob_uploaded"`; the caller must supply `fileName`. Both query keys are camel-case.
- Download: caller supplies the artifact blob UUID and its encryption key; sends `Accept: */*`.

## 3. Request contracts and algorithm identifiers

The tables report the C# declarations: `required` is a C# initialization requirement, `[Required]` and other attributes are DataAnnotations, and nullable types are shown explicitly. An absent initializer is not a server default. The SDK does not recursively invoke DataAnnotations validation in `SendAsync`.

| Request class | Discriminator value from validation |
|---|---|
| `Chi2JobSendRequestModel` | `chi2` |
| `FClassifJobSendRequestModel` | `f_classif` |
| `FRegressionJobSendRequestModel` | `f_regression` |
| `GenericUnivariateSelectJobSendRequestModel` | `GenericUnivariateSelect` |
| `MutualInfoClassifJobSendRequestModel` | `mutual_info_classif` |
| `MutualInfoRegressionJobSendRequestModel` | `mutual_info_regression` |
| `RFECVJobSendRequestModel` | `RFECV` |
| `RFEJobSendRequestModel` | `RFE` |
| `RRegressionJobSendRequestModel` | `r_regression` |
| `SelectFdrJobSendRequestModel` | `SelectFdr` |
| `SelectFprJobSendRequestModel` | `SelectFpr` |
| `SelectFromModelJobSendRequestModel` | `SelectFromModel` |
| `SelectFweJobSendRequestModel` | `SelectFwe` |
| `SelectKBestJobSendRequestModel` | `SelectKBest` |
| `SelectPercentileJobSendRequestModel` | `SelectPercentile` |
| `SequentialFeatureSelectorJobSendRequestModel` | `SequentialFeatureSelector` |
| `VarianceThresholdJobSendRequestModel` | `VarianceThreshold` |

**Total concrete job request classes:** 17.

## 4. Example request and C# invocation

**Illustrative only:** replace the UUIDs, column names, file paths and keys with values from your actual model and input artifacts. The example is shaped to the SDK request contract; algorithm compatibility and runtime behavior are not tested.

Request type: `VarianceThresholdJobSendRequestModel`.

```json
{
  "input": {
    "input_blob_id": "22222222-2222-4222-8222-222222222222",
    "feature_columns": [
      "feature_1",
      "feature_2"
    ],
    "file_format": "csv",
    "algorithm_type": "VarianceThreshold",
    "algorithm_params": {
      "threshold": 0.0
    },
    "data_type": "numeric",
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
    "name": "featureselection-example",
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
using ParallelModel.Sdk.ML.FeatureSelection.Models.Requests;
 
VarianceThresholdJobSendRequestModel request =
    JsonSerializer.Deserialize<VarianceThresholdJobSendRequestModel>(
        await File.ReadAllTextAsync("request.json"))
    ?? throw new InvalidOperationException("Request JSON is null.");

ParallelModelFeatureSelectionSendResponseModel response = await client.FeatureSelectionClient.SendAsync(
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

### `Chi2JobSendRequestModel`

Source: `Models/Requests/Chi2JobSendRequestModel.cs`.

#### `Chi2JobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `Chi2InputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `Chi2InputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `Chi2AlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `Chi2EvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

- `Chi2AlgorithmParamsModel`: no JSON-annotated auto-properties declared in this class.

#### `Chi2EvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only chi2 is supported.
- file_format must not be empty.


### `FClassifJobSendRequestModel`

Source: `Models/Requests/FClassifJobSendRequestModel.cs`.

#### `FClassifJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `FClassifInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `FClassifInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `FClassifAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `FClassifEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

- `FClassifAlgorithmParamsModel`: no JSON-annotated auto-properties declared in this class.

#### `FClassifEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only f_classif is supported.
- file_format must not be empty.


### `FRegressionJobSendRequestModel`

Source: `Models/Requests/FRegressionJobSendRequestModel.cs`.

#### `FRegressionJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `FRegressionInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `FRegressionInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `FRegressionAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `FRegressionEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `FRegressionAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `center` | `Center`: `bool` | C# `required` | Center. See the declared type and validation. |
| `force_finite` | `ForceFinite`: `bool` | C# `required` | Force finite. See the declared type and validation. |

#### `FRegressionEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only f_regression is supported.
- file_format must not be empty.


### `GenericUnivariateSelectJobSendRequestModel`

Source: `Models/Requests/GenericUnivariateSelectJobSendRequestModel.cs`.

#### `GenericUnivariateSelectJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `GenericUnivariateSelectInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `GenericUnivariateSelectInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `GenericUnivariateSelectAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `GenericUnivariateSelectEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `GenericUnivariateSelectAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `score_func` | `ScoreFunc`: `string` | C# `required`; `Required` | Score func. See the declared type and validation. |
| `mode` | `Mode`: `string` | C# `required`; `Required` | Mode. See the declared type and validation. |
| `param` | `Param`: `int` | C# `required` | Param. See the declared type and validation. |

#### `GenericUnivariateSelectEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only GenericUnivariateSelect is supported.
- file_format must not be empty.


### `IParallelModelFeatureSelectionSendRequest`

Source: `Models/Requests/IParallelModelFeatureSelectionSendRequest.cs`.

- `IParallelModelFeatureSelectionSendRequest`: no JSON-annotated auto-properties declared in this class.

Interface declaration:
```csharp
public interface IParallelModelFeatureSelectionSendRequest
{
}
```


### `MutualInfoClassifJobSendRequestModel`

Source: `Models/Requests/MutualInfoClassifJobSendRequestModel.cs`.

#### `MutualInfoClassifJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `MutualInfoClassifInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `MutualInfoClassifInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `MutualInfoClassifAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `MutualInfoClassifEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `MutualInfoClassifAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_neighbors` | `NNeighbors`: `int` | C# `required` | N neighbors. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `MutualInfoClassifEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only mutual_info_classif is supported.
- file_format must not be empty.


### `MutualInfoRegressionJobSendRequestModel`

Source: `Models/Requests/MutualInfoRegressionJobSendRequestModel.cs`.

#### `MutualInfoRegressionJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `MutualInfoRegressionInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `MutualInfoRegressionInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `MutualInfoRegressionAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `MutualInfoRegressionEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `MutualInfoRegressionAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_neighbors` | `NNeighbors`: `int` | C# `required` | N neighbors. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `MutualInfoRegressionEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only mutual_info_regression is supported.
- file_format must not be empty.


### `ParallelModelFeatureSelectionOutputModel`

Source: `Models/Requests/ParallelModelFeatureSelectionOutputModel.cs`.

#### `ParallelModelFeatureSelectionOutputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `name` | `Name`: `string` | C# `required`; `Required` | Output name |
| `description` | `Description`: `string?` | Not C# `required` | Output description |
| `record_type` | `RecordType`: `string` | Not C# `required`; Default `"Generic"` | Storage record type |
| `access_tier` | `AccessTier`: `string` | Not C# `required`; Default `"Hot"` | Storage access tier |
| `tags` | `Tags`: `List<string>` | Not C# `required`; Default `[]` | Output tags |


### `RFECVJobSendRequestModel`

Source: `Models/Requests/RFECVJobSendRequestModel.cs`.

#### `RFECVJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `RFECVInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `RFECVInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `RFECVAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `RFECVEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `RFECVAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `RFECVEstimatorModel` | C# `required`; `Required` | Estimator. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `scoring` | `Scoring`: `string` | C# `required`; `Required` | Scoring. See the declared type and validation. |
| `step` | `Step`: `int` | C# `required` | Step. See the declared type and validation. |
| `min_features_to_select` | `MinFeaturesToSelect`: `int` | C# `required` | Min features to select. See the declared type and validation. |

#### `RFECVEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required`; `Required` | Type. See the declared type and validation. |
| `params` | `Params`: `RFECVEstimatorParamsModel` | C# `required`; `Required` | Params. See the declared type and validation. |

#### `RFECVEstimatorParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `RFECVEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only RFECV is supported.
- file_format must not be empty.


### `RFEJobSendRequestModel`

Source: `Models/Requests/RFEJobSendRequestModel.cs`.

#### `RFEJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `RFEInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `RFEInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `RFEAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `RFEEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `RFEAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `RFEEstimatorModel` | C# `required`; `Required` | Estimator. See the declared type and validation. |
| `n_features_to_select` | `NFeaturesToSelect`: `int` | C# `required` | N features to select. See the declared type and validation. |
| `step` | `Step`: `int` | C# `required` | Step. See the declared type and validation. |

#### `RFEEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required`; `Required` | Type. See the declared type and validation. |
| `params` | `Params`: `RFEEstimatorParamsModel` | C# `required`; `Required` | Params. See the declared type and validation. |

#### `RFEEstimatorParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `RFEEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only RFE is supported.
- file_format must not be empty.


### `RRegressionJobSendRequestModel`

Source: `Models/Requests/RRegressionJobSendRequestModel.cs`.

#### `RRegressionJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `RRegressionInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `RRegressionInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `RRegressionAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `RRegressionEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `RRegressionAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `center` | `Center`: `bool` | C# `required` | Center. See the declared type and validation. |
| `force_finite` | `ForceFinite`: `bool` | C# `required` | Force finite. See the declared type and validation. |

#### `RRegressionEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only r_regression is supported.
- file_format must not be empty.


### `SelectFdrJobSendRequestModel`

Source: `Models/Requests/SelectFdrJobSendRequestModel.cs`.

#### `SelectFdrJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `SelectFdrInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `SelectFdrInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `SelectFdrAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `SelectFdrEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `SelectFdrAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `score_func` | `ScoreFunc`: `string` | C# `required`; `Required` | Score func. See the declared type and validation. |
| `alpha` | `Alpha`: `double` | C# `required` | Alpha. See the declared type and validation. |

#### `SelectFdrEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only SelectFdr is supported.
- file_format must not be empty.


### `SelectFprJobSendRequestModel`

Source: `Models/Requests/SelectFprJobSendRequestModel.cs`.

#### `SelectFprJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `SelectFprInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `SelectFprInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `SelectFprAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `SelectFprEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `SelectFprAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `score_func` | `ScoreFunc`: `string` | C# `required`; `Required` | Score func. See the declared type and validation. |
| `alpha` | `Alpha`: `double` | C# `required` | Alpha. See the declared type and validation. |

#### `SelectFprEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only SelectFpr is supported.
- file_format must not be empty.


### `SelectFromModelJobSendRequestModel`

Source: `Models/Requests/SelectFromModelJobSendRequestModel.cs`.

#### `SelectFromModelJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `SelectFromModelInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `SelectFromModelInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `SelectFromModelAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `SelectFromModelEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `SelectFromModelAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `SelectFromModelEstimatorModel` | C# `required`; `Required` | Estimator. See the declared type and validation. |
| `threshold` | `Threshold`: `string` | C# `required`; `Required` | Threshold used by the operation |

#### `SelectFromModelEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required`; `Required` | Type. See the declared type and validation. |
| `params` | `Params`: `SelectFromModelEstimatorParamsModel` | C# `required`; `Required` | Params. See the declared type and validation. |

#### `SelectFromModelEstimatorParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_estimators` | `NEstimators`: `int` | C# `required` | N estimators. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `SelectFromModelEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only SelectFromModel is supported.
- file_format must not be empty.


### `SelectFweJobSendRequestModel`

Source: `Models/Requests/SelectFweJobSendRequestModel.cs`.

#### `SelectFweJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `SelectFweInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `SelectFweInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `SelectFweAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `SelectFweEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `SelectFweAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `score_func` | `ScoreFunc`: `string` | C# `required`; `Required` | Score func. See the declared type and validation. |
| `alpha` | `Alpha`: `double` | C# `required` | Alpha. See the declared type and validation. |

#### `SelectFweEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only SelectFwe is supported.
- file_format must not be empty.


### `SelectKBestJobSendRequestModel`

Source: `Models/Requests/SelectKBestJobSendRequestModel.cs`.

#### `SelectKBestJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `SelectKBestInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `SelectKBestInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `SelectKBestAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `SelectKBestEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `SelectKBestAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `score_func` | `ScoreFunc`: `string` | C# `required`; `Required` | Score func. See the declared type and validation. |
| `k` | `K`: `int` | C# `required` | K. See the declared type and validation. |

#### `SelectKBestEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only SelectKBest is supported.
- file_format must not be empty.


### `SelectPercentileJobSendRequestModel`

Source: `Models/Requests/SelectPercentileJobSendRequestModel.cs`.

#### `SelectPercentileJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `SelectPercentileInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `SelectPercentileInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `SelectPercentileAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `SelectPercentileEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `SelectPercentileAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `score_func` | `ScoreFunc`: `string` | C# `required`; `Required` | Score func. See the declared type and validation. |
| `percentile` | `Percentile`: `int` | C# `required` | Percentile. See the declared type and validation. |

#### `SelectPercentileEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only SelectPercentile is supported.
- file_format must not be empty.


### `SequentialFeatureSelectorJobSendRequestModel`

Source: `Models/Requests/SequentialFeatureSelectorJobSendRequestModel.cs`.

#### `SequentialFeatureSelectorJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `SequentialFeatureSelectorInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `SequentialFeatureSelectorInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `SequentialFeatureSelectorAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `SequentialFeatureSelectorEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |

#### `SequentialFeatureSelectorAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `estimator` | `Estimator`: `SequentialFeatureSelectorEstimatorModel` | C# `required`; `Required` | Estimator. See the declared type and validation. |
| `n_features_to_select` | `NFeaturesToSelect`: `int` | C# `required` | N features to select. See the declared type and validation. |
| `cv` | `Cv`: `int` | C# `required` | Cv. See the declared type and validation. |
| `direction` | `Direction`: `string` | C# `required`; `Required` | Direction. See the declared type and validation. |

#### `SequentialFeatureSelectorEstimatorModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `type` | `Type`: `string` | C# `required`; `Required` | Type. See the declared type and validation. |
| `params` | `Params`: `SequentialFeatureSelectorEstimatorParamsModel` | C# `required`; `Required` | Params. See the declared type and validation. |

#### `SequentialFeatureSelectorEstimatorParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `SequentialFeatureSelectorEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only SequentialFeatureSelector is supported.
- file_format must not be empty.


### `VarianceThresholdJobSendRequestModel`

Source: `Models/Requests/VarianceThresholdJobSendRequestModel.cs`.

#### `VarianceThresholdJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `VarianceThresholdInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelFeatureSelectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `VarianceThresholdInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required` | Existing input data blob identifier |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `algorithm_type` | `AlgorithmType`: `string` | C# `required`; `Required` | Algorithm discriminator |
| `algorithm_params` | `AlgorithmParams`: `VarianceThresholdAlgorithmParamsModel` | C# `required`; `Required` | Algorithm-specific parameter object |
| `evaluation` | `Evaluation`: `VarianceThresholdEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |
| `target_column` | `TargetColumn`: `string?` | Not C# `required` | Target/label column |

#### `VarianceThresholdAlgorithmParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `threshold` | `Threshold`: `double` | C# `required` | Threshold used by the operation |

#### `VarianceThresholdEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |
| `stratify` | `Stratify`: `bool` | C# `required` | Stratification setting |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only VarianceThreshold is supported.
- file_format must not be empty.


## 6. Response models and decoding


### `ParallelModelFeatureSelectionCancelResponseModel`

Source: `Models/ParallelModelFeatureSelectionCancelResponseModel.cs`.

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
- `"JSON does not match a feature selection cancel success or error response."`
- `$"Could not deserialize {typeof(T).Name} response."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.


### `ParallelModelFeatureSelectionExtractResponseModel`

Source: `Models/ParallelModelFeatureSelectionExtractResponseModel.cs`.

#### `ParallelModelFeatureSelectionExtractResponseModel`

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

- `"FeatureSelection extract response JSON was null."`
- `"Expected a feature selection extract response JSON object."`


### `ParallelModelFeatureSelectionLogResponseModel`

Source: `Models/ParallelModelFeatureSelectionLogResponseModel.cs`.

#### `ParallelModelFeatureSelectionLogResponseModel`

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


### `ParallelModelFeatureSelectionResultResponseModel`

Source: `Models/ParallelModelFeatureSelectionResultResponseModel.cs`.

- `Properties` stores arbitrary JSON members using `[JsonExtensionData]`.
- `ArtifactFiles` reads `artifact_files` from that dictionary; absent field returns null, non-array or non-string entries raise `JsonException`.

**Decoding checks / errors declared in source**

- `"artifact_files must be a JSON array."`
- `"artifact_files entries must be JSON strings."`
- `"FeatureSelection result response must be a JSON object."`
- `"FeatureSelection result response was null."`

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelFeatureSelectionSendResponseModel`

Source: `Models/ParallelModelFeatureSelectionSendResponseModel.cs`.

#### `ParallelModelFeatureSelectionSendResponseModel`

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

- `"FeatureSelection send response must be a JSON object."`
- `"FeatureSelection send response is missing job_id or status."`
- `"FeatureSelection send response could not be deserialized."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelFeatureSelectionStatusResponseModel`

Source: `Models/ParallelModelFeatureSelectionStatusResponseModel.cs`.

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
- `"JSON does not match a feature selection status success or error response."`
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

- Reviewed `FeatureSelection(2).zip` and its 26 C# files; source paths and declarations are listed in the references above.
- REST routes, method signatures, header names, return types and field attributes were extracted from the provided SDK source. Across the source files, 377 JSON-annotated property declarations were identified.
- The representative request was statically checked for declared JSON field names and presence of C# `required` fields; it is generated from the contract; no original controller or job/send example JSON was present in this module archive, so controller parity and original example parity cannot be asserted.
- No server calls, compilation, integration tests, artifact-content checks or algorithm execution were performed.
- This documentation does not modify the SDK source files or archives.
