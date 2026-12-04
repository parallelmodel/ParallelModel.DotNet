# Impute SDK specification

**Module:** Missing-value imputation  
**Source archive:** `Impute` (13 C# files)  
**Namespace:** `ParallelModel.Sdk.ML.Impute`  
**Client:** `ParallelModelImputeClient` via `ParallelModelClient.ImputeClient`

## 1. Purpose and scope

Submit missing-value handling or missingness-indicator generation using one source blob. Individual request contracts describe the imputation settings, missing tokens and evaluation inputs.

This document describes the supplied C# SDK snapshot, not a newly proposed server contract. It follows the verification-oriented structure of `Cluster-Specification.md`. The examples below are newly constructed from the source declarations; there were no separate JSON/job example files or server controllers in this module archive. The SDK root client supplied earlier was used to confirm client registration and shared transport behavior.

## 2. Client operations and REST routes

All paths below are relative to the configured **Core API** base URI. The base path is `api/v1/ml/model/{modelId}/impute/job`. The shared SDK attaches a bearer access token and the `X-ParallelModel-Region` header.

| SDK operation | HTTP | Relative route | Return type |
|---|---|---|---|
| `SendAsync` | POST | `api/v1/ml/model/{modelId}/impute/job/send` | `Task<ParallelModelImputeSendResponseModel>` |
| `CancelAsync` | POST | `api/v1/ml/model/{modelId}/impute/job/{jobId}/cancel` | `Task<ParallelModelImputeCancelResponseModel>` |
| `StatusAsync` | GET | `api/v1/ml/model/{modelId}/impute/job/{jobId}/status` | `Task<ParallelModelImputeStatusResponseModel>` |
| `LogAsync` | GET | `api/v1/ml/model/{modelId}/impute/job/{jobId}/log` | `Task<IReadOnlyList<ParallelModelImputeLogResponseModel>>` |
| `ResultAsync` | GET | `api/v1/ml/model/{modelId}/impute/job/{jobId}/result` | `Task<ParallelModelImputeResultResponseModel>` |
| `ExtractAsync` | POST | `api/v1/ml/model/{modelId}/impute/job/{jobId}/artifact/extract` | `Task<ParallelModelImputeExtractResponseModel>` |
| `DownloadBytesAsync` | GET | `api/v1/ml/model/{modelId}/impute/job/{jobId}/artifact/{blobId}/download` | `Task<byte[]>` |

### Method signatures

```csharp
public async Task<ParallelModelImputeSendResponseModel> SendAsync<TRequest>(
    Guid modelId,
    TRequest request,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
    where TRequest : class, IParallelModelImputeSendRequest;
public async Task<ParallelModelImputeCancelResponseModel> CancelAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelImputeStatusResponseModel> StatusAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<IReadOnlyList<ParallelModelImputeLogResponseModel>> LogAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelImputeResultResponseModel> ResultAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    string inputEncryptionKey,
    string eventType = "impute_blob_uploaded",
    string fileName = "result.json",
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelImputeExtractResponseModel> ExtractAsync(
    Guid modelId,
    Guid jobId,
    string fileName,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    string eventType = "impute_blob_uploaded",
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

- Result: `eventType = "impute_blob_uploaded"`, `fileName = "result.json"`.
- Extract: `eventType = "impute_blob_uploaded"`; the caller must supply `fileName`. Both query keys are camel-case.
- Download: caller supplies the artifact blob UUID and its encryption key; sends `Accept: */*`.

## 3. Request contracts and algorithm identifiers

The tables report the C# declarations: `required` is a C# initialization requirement, `[Required]` and other attributes are DataAnnotations, and nullable types are shown explicitly. An absent initializer is not a server default. The SDK does not recursively invoke DataAnnotations validation in `SendAsync`.

| Request class | Discriminator value from validation |
|---|---|
| `IterativeImputerJobSendRequestModel` | `IterativeImputer` |
| `KNNImputerJobSendRequestModel` | `KNNImputer` |
| `MissingIndicatorJobSendRequestModel` | `MissingIndicator` |
| `SimpleImputerJobSendRequestModel` | `SimpleImputer` |

**Total concrete job request classes:** 4.

## 4. Example request and C# invocation

**Illustrative only:** replace the UUIDs, column names, file paths and keys with values from your actual model and input artifacts. The example is shaped to the SDK request contract; algorithm compatibility and runtime behavior are not tested.

Request type: `SimpleImputerJobSendRequestModel`.

```json
{
  "input": {
    "input_blob_id": "22222222-2222-4222-8222-222222222222",
    "feature_columns": [
      "feature_1",
      "feature_2"
    ],
    "file_format": "csv",
    "classifier_type": "SimpleImputer",
    "classifier_params": {
      "strategy": "mean",
      "add_indicator": false,
      "keep_empty_features": true
    },
    "data_type": "numeric",
    "missing_tokens": [
      "",
      "NaN"
    ],
    "target_column": "target",
    "keep_other_columns": true,
    "evaluation": {
      "test_size": 0.2,
      "random_state": 42,
      "shuffle": true
    },
    "generate_graphs": false
  },
  "output": {
    "name": "impute-example",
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
using ParallelModel.Sdk.ML.Impute.Models.Requests;
 
SimpleImputerJobSendRequestModel request =
    JsonSerializer.Deserialize<SimpleImputerJobSendRequestModel>(
        await File.ReadAllTextAsync("request.json"))
    ?? throw new InvalidOperationException("Request JSON is null.");

ParallelModelImputeSendResponseModel response = await client.ImputeClient.SendAsync(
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

### `IParallelModelImputeSendRequest`

Source: `Models/Requests/IParallelModelImputeSendRequest.cs`.

- `IParallelModelImputeSendRequest`: no JSON-annotated auto-properties declared in this class.

Interface declaration:
```csharp
public interface IParallelModelImputeSendRequest
{
}
```


### `IterativeImputerJobSendRequestModel`

Source: `Models/Requests/IterativeImputerJobSendRequestModel.cs`.

#### `IterativeImputerJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `IterativeImputerInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelImputeOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `IterativeImputerInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `classifier_type` | `ClassifierType`: `string` | C# `required`; `Required` | Algorithm/estimator discriminator |
| `classifier_params` | `ClassifierParams`: `IterativeImputerClassifierParamsModel` | C# `required`; `Required` | Estimator-specific parameter object |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `missing_tokens` | `MissingTokens`: `List<string>` | C# `required`; `Required` | Tokens treated as missing |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required`; `Required`; Default `true` | Whether to retain columns outside the selected feature set |
| `evaluation` | `Evaluation`: `IterativeImputerEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `IterativeImputerClassifierParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `max_iter` | `MaxIter`: `int` | C# `required` | Max iter. See the declared type and validation. |
| `initial_strategy` | `InitialStrategy`: `string` | C# `required`; `Required` | Initial strategy. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `add_indicator` | `AddIndicator`: `bool` | C# `required` | Whether to add missingness indicator features |

#### `IterativeImputerEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only IterativeImputer is supported.
- file_format must not be empty.
- data_type must not be empty.


### `KNNImputerJobSendRequestModel`

Source: `Models/Requests/KNNImputerJobSendRequestModel.cs`.

#### `KNNImputerJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `KNNImputerInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelImputeOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `KNNImputerInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `classifier_type` | `ClassifierType`: `string` | C# `required`; `Required` | Algorithm/estimator discriminator |
| `classifier_params` | `ClassifierParams`: `KNNImputerClassifierParamsModel` | C# `required`; `Required` | Estimator-specific parameter object |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `missing_tokens` | `MissingTokens`: `List<string>` | C# `required`; `Required` | Tokens treated as missing |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required`; `Required`; Default `true` | Whether to retain columns outside the selected feature set |
| `evaluation` | `Evaluation`: `KNNImputerEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `KNNImputerClassifierParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_neighbors` | `NNeighbors`: `int` | C# `required` | N neighbors. See the declared type and validation. |
| `weights` | `Weights`: `string` | C# `required`; `Required` | Weights. See the declared type and validation. |
| `add_indicator` | `AddIndicator`: `bool` | C# `required` | Whether to add missingness indicator features |

#### `KNNImputerEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only KNNImputer is supported.
- file_format must not be empty.
- data_type must not be empty.


### `MissingIndicatorJobSendRequestModel`

Source: `Models/Requests/MissingIndicatorJobSendRequestModel.cs`.

#### `MissingIndicatorJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `MissingIndicatorInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelImputeOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `MissingIndicatorInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `classifier_type` | `ClassifierType`: `string` | C# `required`; `Required` | Algorithm/estimator discriminator |
| `classifier_params` | `ClassifierParams`: `MissingIndicatorClassifierParamsModel` | C# `required`; `Required` | Estimator-specific parameter object |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `missing_tokens` | `MissingTokens`: `List<string>` | C# `required`; `Required` | Tokens treated as missing |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required`; `Required`; Default `true` | Whether to retain columns outside the selected feature set |
| `evaluation` | `Evaluation`: `MissingIndicatorEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `MissingIndicatorClassifierParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `features` | `Features`: `string` | C# `required`; `Required` | Features. See the declared type and validation. |
| `sparse` | `Sparse`: `bool` | C# `required` | Sparse. See the declared type and validation. |
| `error_on_new` | `ErrorOnNew`: `bool` | C# `required` | Error on new. See the declared type and validation. |

#### `MissingIndicatorEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only MissingIndicator is supported.
- file_format must not be empty.
- data_type must not be empty.


### `ParallelModelImputeOutputModel`

Source: `Models/Requests/ParallelModelImputeOutputModel.cs`.

#### `ParallelModelImputeOutputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `name` | `Name`: `string` | C# `required`; `Required` | Output name |
| `description` | `Description`: `string?` | Not C# `required` | Output description |
| `record_type` | `RecordType`: `string` | Not C# `required`; Default `"Generic"` | Storage record type |
| `access_tier` | `AccessTier`: `string` | Not C# `required`; Default `"Hot"` | Storage access tier |
| `tags` | `Tags`: `List<string>` | Not C# `required`; Default `[]` | Output tags |


### `SimpleImputerJobSendRequestModel`

Source: `Models/Requests/SimpleImputerJobSendRequestModel.cs`.

#### `SimpleImputerJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `SimpleImputerInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelImputeOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `SimpleImputerInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `classifier_type` | `ClassifierType`: `string` | C# `required`; `Required` | Algorithm/estimator discriminator |
| `classifier_params` | `ClassifierParams`: `SimpleImputerClassifierParamsModel` | C# `required`; `Required` | Estimator-specific parameter object |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `missing_tokens` | `MissingTokens`: `List<string>` | C# `required`; `Required` | Tokens treated as missing |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required`; `Required`; Default `true` | Whether to retain columns outside the selected feature set |
| `evaluation` | `Evaluation`: `SimpleImputerEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `SimpleImputerClassifierParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `strategy` | `Strategy`: `string` | C# `required`; `Required` | Imputation strategy |
| `add_indicator` | `AddIndicator`: `bool` | C# `required` | Whether to add missingness indicator features |
| `keep_empty_features` | `KeepEmptyFeatures`: `bool` | C# `required` | Whether to retain empty features |

#### `SimpleImputerEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only SimpleImputer is supported.
- file_format must not be empty.
- data_type must not be empty.


## 6. Response models and decoding


### `ParallelModelImputeCancelResponseModel`

Source: `Models/ParallelModelImputeCancelResponseModel.cs`.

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
- `"JSON does not match a impute cancel success or error response."`
- `$"Could not deserialize {typeof(T).Name} response."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.


### `ParallelModelImputeExtractResponseModel`

Source: `Models/ParallelModelImputeExtractResponseModel.cs`.

#### `ParallelModelImputeExtractResponseModel`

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

- `"Impute extract response JSON was null."`
- `"Expected a impute extract response JSON object."`


### `ParallelModelImputeLogResponseModel`

Source: `Models/ParallelModelImputeLogResponseModel.cs`.

#### `ParallelModelImputeLogResponseModel`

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


### `ParallelModelImputeResultResponseModel`

Source: `Models/ParallelModelImputeResultResponseModel.cs`.

- `Properties` stores arbitrary JSON members using `[JsonExtensionData]`.
- `ArtifactFiles` reads `artifact_files` from that dictionary; absent field returns null, non-array or non-string entries raise `JsonException`.

**Decoding checks / errors declared in source**

- `"artifact_files must be a JSON array."`
- `"artifact_files entries must be JSON strings."`
- `"Impute result response must be a JSON object."`
- `"Impute result response was null."`

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelImputeSendResponseModel`

Source: `Models/ParallelModelImputeSendResponseModel.cs`.

#### `ParallelModelImputeSendResponseModel`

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

- `"Impute send response must be a JSON object."`
- `"Impute send response is missing job_id or status."`
- `"Impute send response could not be deserialized."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelImputeStatusResponseModel`

Source: `Models/ParallelModelImputeStatusResponseModel.cs`.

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
- `"JSON does not match a impute status success or error response."`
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

- Reviewed `Impute(9).zip` and its 13 C# files; source paths and declarations are listed in the references above.
- REST routes, method signatures, header names, return types and field attributes were extracted from the provided SDK source. Across the source files, 134 JSON-annotated property declarations were identified.
- The representative request was statically checked for declared JSON field names and presence of C# `required` fields; it is generated from the contract; no original controller or job/send example JSON was present in this module archive, so controller parity and original example parity cannot be asserted.
- No server calls, compilation, integration tests, artifact-content checks or algorithm execution were performed.
- This documentation does not modify the SDK source files or archives.
