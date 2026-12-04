# Preprocessing SDK specification

**Module:** Preprocessing  
**Source archive:** `Preprocessing` (16 C# files)  
**Namespace:** `ParallelModel.Sdk.ML.Preprocessing`  
**Client:** `ParallelModelPreprocessingClient` via `ParallelModelClient.PreprocessingClient`

## 1. Purpose and scope

Submit transformations of input table data using the specified preprocessor, parameters and columns. The individual request models determine the available options.

This document describes the supplied C# SDK snapshot, not a newly proposed server contract. It follows the verification-oriented structure of `Cluster-Specification.md`. The examples below are newly constructed from the source declarations; there were no separate JSON/job example files or server controllers in this module archive. The SDK root client supplied earlier was used to confirm client registration and shared transport behavior.

## 2. Client operations and REST routes

All paths below are relative to the configured **Core API** base URI. The base path is `api/v1/ml/model/{modelId}/preprocessing/job`. The shared SDK attaches a bearer access token and the `X-ParallelModel-Region` header.

| SDK operation | HTTP | Relative route | Return type |
|---|---|---|---|
| `SendAsync` | POST | `api/v1/ml/model/{modelId}/preprocessing/job/send` | `Task<ParallelModelPreprocessingSendResponseModel>` |
| `CancelAsync` | POST | `api/v1/ml/model/{modelId}/preprocessing/job/{jobId}/cancel` | `Task<ParallelModelPreprocessingCancelResponseModel>` |
| `StatusAsync` | GET | `api/v1/ml/model/{modelId}/preprocessing/job/{jobId}/status` | `Task<ParallelModelPreprocessingStatusResponseModel>` |
| `LogAsync` | GET | `api/v1/ml/model/{modelId}/preprocessing/job/{jobId}/log` | `Task<IReadOnlyList<ParallelModelPreprocessingLogResponseModel>>` |
| `ResultAsync` | GET | `api/v1/ml/model/{modelId}/preprocessing/job/{jobId}/result` | `Task<ParallelModelPreprocessingResultResponseModel>` |
| `ExtractAsync` | POST | `api/v1/ml/model/{modelId}/preprocessing/job/{jobId}/artifact/extract` | `Task<ParallelModelPreprocessingExtractResponseModel>` |
| `DownloadBytesAsync` | GET | `api/v1/ml/model/{modelId}/preprocessing/job/{jobId}/artifact/{blobId}/download` | `Task<byte[]>` |

### Method signatures

```csharp
public async Task<ParallelModelPreprocessingSendResponseModel> SendAsync<TRequest>(
    Guid modelId,
    TRequest request,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
    where TRequest : class, IParallelModelPreprocessingSendRequest;
public async Task<ParallelModelPreprocessingCancelResponseModel> CancelAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelPreprocessingStatusResponseModel> StatusAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<IReadOnlyList<ParallelModelPreprocessingLogResponseModel>> LogAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelPreprocessingResultResponseModel> ResultAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    string inputEncryptionKey,
    string eventType = "preprocessing_blob_uploaded",
    string fileName = "result.json",
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelPreprocessingExtractResponseModel> ExtractAsync(
    Guid modelId,
    Guid jobId,
    string fileName,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    string eventType = "preprocessing_blob_uploaded",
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

- Result: `eventType = "preprocessing_blob_uploaded"`, `fileName = "result.json"`.
- Extract: `eventType = "preprocessing_blob_uploaded"`; the caller must supply `fileName`. Both query keys are camel-case.
- Download: caller supplies the artifact blob UUID and its encryption key; sends `Accept: */*`.

## 3. Request contracts and algorithm identifiers

The tables report the C# declarations: `required` is a C# initialization requirement, `[Required]` and other attributes are DataAnnotations, and nullable types are shown explicitly. An absent initializer is not a server default. The SDK does not recursively invoke DataAnnotations validation in `SendAsync`.

| Request class | Discriminator value from validation |
|---|---|
| `FunctionTransformerJobSendRequestModel` | `FunctionTransformer` |
| `KBinsDiscretizerJobSendRequestModel` | `KBinsDiscretizer` |
| `LabelBinarizeJobSendRequestModel` | `label_binarize` |
| `NormalizeJobSendRequestModel` | `normalize` |
| `OneHotEncoderJobSendRequestModel` | `OneHotEncoder` |
| `QuantileTransformerJobSendRequestModel` | `QuantileTransformer` |
| `StandardScalerJobSendRequestModel` | `StandardScaler` |

**Total concrete job request classes:** 7.

## 4. Example request and C# invocation

**Illustrative only:** replace the UUIDs, column names, file paths and keys with values from your actual model and input artifacts. The example is shaped to the SDK request contract; algorithm compatibility and runtime behavior are not tested.

Request type: `StandardScalerJobSendRequestModel`.

```json
{
  "input": {
    "input_blob_id": "22222222-2222-4222-8222-222222222222",
    "feature_columns": [
      "feature_1",
      "feature_2"
    ],
    "file_format": "csv",
    "preprocessor_type": "StandardScaler",
    "preprocessor_params": {},
    "target_column": "target",
    "keep_other_columns": true,
    "generate_graphs": false
  },
  "output": {
    "name": "preprocessing-example",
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
using ParallelModel.Sdk.ML.Preprocessing.Models.Requests;
 
StandardScalerJobSendRequestModel request =
    JsonSerializer.Deserialize<StandardScalerJobSendRequestModel>(
        await File.ReadAllTextAsync("request.json"))
    ?? throw new InvalidOperationException("Request JSON is null.");

ParallelModelPreprocessingSendResponseModel response = await client.PreprocessingClient.SendAsync(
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

### `FunctionTransformerJobSendRequestModel`

Source: `Models/Requests/FunctionTransformerJobSendRequestModel.cs`.

#### `FunctionTransformerJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `FunctionTransformerInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelPreprocessingOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `FunctionTransformerInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `preprocessor_type` | `PreprocessorType`: `string` | C# `required`; `Required` | Preprocessor discriminator |
| `preprocessor_params` | `PreprocessorParams`: `FunctionTransformerParams` | C# `required`; `Required` | Preprocessing parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required`; `MinLength(1)` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string?` | Not C# `required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required` | Whether to retain columns outside the selected feature set |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `FunctionTransformerParams`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `func` | `Func`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Func. See the declared type and validation. |
| `inverse_func` | `InverseFunc`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Inverse func. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only FunctionTransformer is supported.
- file_format must not be empty.
- feature_columns must contain valid column names.
- func must not be empty or whitespace.
- inverse_func must not be empty or whitespace.


### `IParallelModelPreprocessingSendRequest`

Source: `Models/Requests/IParallelModelPreprocessingSendRequest.cs`.

- `IParallelModelPreprocessingSendRequest`: no JSON-annotated auto-properties declared in this class.

Interface declaration:
```csharp
public interface IParallelModelPreprocessingSendRequest
{
}
```


### `KBinsDiscretizerJobSendRequestModel`

Source: `Models/Requests/KBinsDiscretizerJobSendRequestModel.cs`.

#### `KBinsDiscretizerJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `KBinsDiscretizerInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelPreprocessingOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `KBinsDiscretizerInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `preprocessor_type` | `PreprocessorType`: `string` | C# `required`; `Required` | Preprocessor discriminator |
| `preprocessor_params` | `PreprocessorParams`: `KBinsDiscretizerParams` | C# `required`; `Required` | Preprocessing parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required`; `MinLength(1)` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string?` | Not C# `required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required` | Whether to retain columns outside the selected feature set |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `KBinsDiscretizerParams`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_bins` | `NBins`: `int` | C# `required`; `Required`; `Range(2, int.MaxValue)` | N bins. See the declared type and validation. |
| `random_state` | `RandomState`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)`; `Range(0, int.MaxValue)` | Random seed |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only KBinsDiscretizer is supported.
- file_format must not be empty.
- feature_columns must contain valid column names.


### `LabelBinarizeJobSendRequestModel`

Source: `Models/Requests/LabelBinarizeJobSendRequestModel.cs`.

#### `LabelBinarizeJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `LabelBinarizeInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelPreprocessingOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `LabelBinarizeInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `preprocessor_type` | `PreprocessorType`: `string` | C# `required`; `Required` | Preprocessor discriminator |
| `preprocessor_params` | `PreprocessorParams`: `LabelBinarizeParams` | C# `required`; `Required` | Preprocessing parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required` | Whether to retain columns outside the selected feature set |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `LabelBinarizeParams`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `classes` | `Classes`: `List<int>` | C# `required`; `Required`; `MinLength(2)` | Classes. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only label_binarize is supported.
- file_format must not be empty.
- target_column is required for label_binarize.
- feature_columns must contain valid column names.
- classes must not contain duplicate values.


### `NormalizeJobSendRequestModel`

Source: `Models/Requests/NormalizeJobSendRequestModel.cs`.

#### `NormalizeJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `NormalizeInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelPreprocessingOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `NormalizeInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `preprocessor_type` | `PreprocessorType`: `string` | C# `required`; `Required` | Preprocessor discriminator |
| `preprocessor_params` | `PreprocessorParams`: `NormalizeParams` | C# `required`; `Required` | Preprocessing parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required`; `MinLength(1)` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string?` | Not C# `required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required` | Whether to retain columns outside the selected feature set |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `NormalizeParams`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `return_norm` | `ReturnNorm`: `bool` | C# `required` | Return norm. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only normalize is supported.
- file_format must not be empty.
- feature_columns must contain valid column names.


### `OneHotEncoderJobSendRequestModel`

Source: `Models/Requests/OneHotEncoderJobSendRequestModel.cs`.

#### `OneHotEncoderJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `OneHotEncoderInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelPreprocessingOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `OneHotEncoderInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `preprocessor_type` | `PreprocessorType`: `string` | C# `required`; `Required` | Preprocessor discriminator |
| `preprocessor_params` | `PreprocessorParams`: `OneHotEncoderParams` | C# `required`; `Required` | Preprocessing parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required`; `MinLength(1)` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string?` | Not C# `required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required` | Whether to retain columns outside the selected feature set |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `OneHotEncoderParams`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `handle_unknown` | `HandleUnknown`: `string` | C# `required`; `Required` | Handle unknown. See the declared type and validation. |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only OneHotEncoder is supported.
- file_format must not be empty.
- feature_columns must contain valid column names.
- handle_unknown must be one of: error, ignore, infrequent_if_exist, warn.


### `ParallelModelPreprocessingOutputModel`

Source: `Models/Requests/ParallelModelPreprocessingOutputModel.cs`.

#### `ParallelModelPreprocessingOutputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `name` | `Name`: `string` | C# `required`; `Required` | Output name |
| `description` | `Description`: `string?` | Not C# `required` | Output description |
| `record_type` | `RecordType`: `string` | Not C# `required`; Default `"Generic"` | Storage record type |
| `access_tier` | `AccessTier`: `string` | Not C# `required`; Default `"Hot"` | Storage access tier |
| `tags` | `Tags`: `List<string>` | Not C# `required`; Default `[]` | Output tags |


### `QuantileTransformerJobSendRequestModel`

Source: `Models/Requests/QuantileTransformerJobSendRequestModel.cs`.

#### `QuantileTransformerJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `QuantileTransformerInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelPreprocessingOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `QuantileTransformerInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `preprocessor_type` | `PreprocessorType`: `string` | C# `required`; `Required` | Preprocessor discriminator |
| `preprocessor_params` | `PreprocessorParams`: `QuantileTransformerParams` | C# `required`; `Required` | Preprocessing parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required`; `MinLength(1)` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string?` | Not C# `required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required` | Whether to retain columns outside the selected feature set |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `QuantileTransformerParams`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_quantiles` | `NQuantiles`: `int` | C# `required`; `Required`; `Range(1, int.MaxValue)` | N quantiles. See the declared type and validation. |
| `random_state` | `RandomState`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)`; `Range(0, int.MaxValue)` | Random seed |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only QuantileTransformer is supported.
- file_format must not be empty.
- feature_columns must contain valid column names.


### `StandardScalerJobSendRequestModel`

Source: `Models/Requests/StandardScalerJobSendRequestModel.cs`.

#### `StandardScalerJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `StandardScalerInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelPreprocessingOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `StandardScalerInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `preprocessor_type` | `PreprocessorType`: `string` | C# `required`; `Required` | Preprocessor discriminator |
| `preprocessor_params` | `PreprocessorParams`: `StandardScalerParams` | C# `required`; `Required` | Preprocessing parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required`; `MinLength(1)` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string?` | Not C# `required` | Target/label column |
| `keep_other_columns` | `KeepOtherColumns`: `bool` | C# `required` | Whether to retain columns outside the selected feature set |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

- `StandardScalerParams`: no JSON-annotated auto-properties declared in this class.

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only StandardScaler is supported.
- file_format must not be empty.
- feature_columns must contain valid column names.


## 6. Response models and decoding


### `ParallelModelPreprocessingCancelResponseModel`

Source: `Models/ParallelModelPreprocessingCancelResponseModel.cs`.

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
- `"JSON does not match a preprocessing cancel success or error response."`
- `$"Could not deserialize {typeof(T).Name} response."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.


### `ParallelModelPreprocessingExtractResponseModel`

Source: `Models/ParallelModelPreprocessingExtractResponseModel.cs`.

#### `ParallelModelPreprocessingExtractResponseModel`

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

- `"Preprocessing extract response JSON was null."`
- `"Expected a preprocessing extract response JSON object."`


### `ParallelModelPreprocessingLogResponseModel`

Source: `Models/ParallelModelPreprocessingLogResponseModel.cs`.

#### `ParallelModelPreprocessingLogResponseModel`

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


### `ParallelModelPreprocessingResultResponseModel`

Source: `Models/ParallelModelPreprocessingResultResponseModel.cs`.

- `Properties` stores arbitrary JSON members using `[JsonExtensionData]`.
- `ArtifactFiles` reads `artifact_files` from that dictionary; absent field returns null, non-array or non-string entries raise `JsonException`.

**Decoding checks / errors declared in source**

- `"artifact_files must be a JSON array."`
- `"artifact_files entries must be JSON strings."`
- `"Preprocessing result response must be a JSON object."`
- `"Preprocessing result response was null."`

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelPreprocessingSendResponseModel`

Source: `Models/ParallelModelPreprocessingSendResponseModel.cs`.

#### `ParallelModelPreprocessingSendResponseModel`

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

- `"Preprocessing send response must be a JSON object."`
- `"Preprocessing send response is missing job_id or status."`
- `"Preprocessing send response could not be deserialized."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelPreprocessingStatusResponseModel`

Source: `Models/ParallelModelPreprocessingStatusResponseModel.cs`.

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
- `"JSON does not match a preprocessing status success or error response."`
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

- Reviewed `Preprocessing(20261204-170942).zip` and its 16 C# files; source paths and declarations are listed in the references above.
- REST routes, method signatures, header names, return types and field attributes were extracted from the provided SDK source. Across the source files, 139 JSON-annotated property declarations were identified.
- The representative request was statically checked for declared JSON field names and presence of C# `required` fields; it is generated from the contract; no original controller or job/send example JSON was present in this module archive, so controller parity and original example parity cannot be asserted.
- No server calls, compilation, integration tests, artifact-content checks or algorithm execution were performed.
- This documentation does not modify the SDK source files or archives.
