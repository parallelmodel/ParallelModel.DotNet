# Tree SDK specification

**Module:** Decision and extra trees  
**Source archive:** `Tree` (7 C# files)  
**Namespace:** `ParallelModel.Sdk.ML.Tree`  
**Client:** `ParallelModelTreeClient` via `ParallelModelClient.TreeClient`

## 1. Purpose and scope

Submit supervised decision-tree or extra-tree training using separate training and test blobs. The input specifies the feature columns, target column, estimator parameters and tree-artifact options.

This document describes the supplied C# SDK snapshot, not a newly proposed server contract. It follows the verification-oriented structure of `Cluster-Specification.md`. The examples below are newly constructed from the source declarations; there were no separate JSON/job example files or server controllers in this module archive. The SDK root client supplied earlier was used to confirm client registration and shared transport behavior.

## 2. Client operations and REST routes

All paths below are relative to the configured **Core API** base URI. The base path is `api/v1/ml/model/{modelId}/tree/job`. The shared SDK attaches a bearer access token and the `X-ParallelModel-Region` header.

| SDK operation | HTTP | Relative route | Return type |
|---|---|---|---|
| `SendAsync` | POST | `api/v1/ml/model/{modelId}/tree/job/send` | `Task<JsonElement>` |
| `CancelAsync` | POST | `api/v1/ml/model/{modelId}/tree/job/{jobId}/cancel` | `Task<JsonElement>` |
| `StatusAsync` | GET | `api/v1/ml/model/{modelId}/tree/job/{jobId}/status` | `Task<JsonElement>` |
| `LogAsync` | GET | `api/v1/ml/model/{modelId}/tree/job/{jobId}/log` | `Task<JsonElement>` |
| `ResultAsync` | GET | `api/v1/ml/model/{modelId}/tree/job/{jobId}/result` | `Task<JsonElement>` |
| `ExtractAsync` | POST | `api/v1/ml/model/{modelId}/tree/job/{jobId}/artifact/extract` | `Task<JsonElement>` |
| `DownloadBytesAsync` | GET | `api/v1/ml/model/{modelId}/tree/job/{jobId}/artifact/{blobId}/download` | `Task<byte[]>` |
| `DownloadToStreamAsync` | GET | `api/v1/ml/model/{modelId}/tree/job/{jobId}/artifact/{blobId}/download` | `Task` |

### Method signatures

```csharp
public async Task<JsonElement> SendAsync<TRequest>(
    Guid modelId,
    TRequest request,
    string computeSize,
    string trainEncryptionKey,
    string testEncryptionKey,
    string outputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
    where TRequest : class, IParallelModelTreeSendRequest;
public async Task<JsonElement> CancelAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<JsonElement> StatusAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<JsonElement> LogAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<JsonElement> ResultAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    string inputEncryptionKey,
    string eventType = "tree_blob_uploaded",
    string fileName = "result.json",
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<JsonElement> ExtractAsync(
    Guid modelId,
    Guid jobId,
    string fileName,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    string eventType = "tree_blob_uploaded",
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
public async Task DownloadToStreamAsync(
    Guid modelId,
    Guid jobId,
    Guid blobId,
    Stream destination,
    string computeSize,
    string inputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
```

### Headers and input arity

| Operation | Compute size | Input1 key | Input2 key | Output1 key |
|---|---|---|---|---|
| Send | Required | Training key | Test key | Output key |
| Cancel / status / log | Required | — | — | — |
| Result | Required | Artifact input key | — | — |
| Extract | Required | Source artifact key | — | Extracted output key |
| Download | Required | Download blob key | — | — |

Exact header names declared by the client:

- `X-ParallelModel-Compute-Size`
- `X-ParallelModel-Encryption-Key-Input1`
- `X-ParallelModel-Encryption-Key-Input2`
- `X-ParallelModel-Encryption-Key-Output1`

Encryption keys passed through header parameters must be non-empty valid Base64 strings that decode to exactly 32 bytes. Treat keys as secrets and do not log them.
Compute size is required and trimmed before sending. The client does not enumerate allowed compute-size values.

### Result, extraction and download defaults

- Result: `eventType = "tree_blob_uploaded"`, `fileName = "result.json"`.
- Extract: `eventType = "tree_blob_uploaded"`; the caller must supply `fileName`. Both query keys are camel-case.
- Download: caller supplies the artifact blob UUID and its encryption key; sends `Accept: */*`. The stream overload writes to a caller-owned writable stream.

## 3. Request contracts and algorithm identifiers

The tables report the C# declarations: `required` is a C# initialization requirement, `[Required]` and other attributes are DataAnnotations, and nullable types are shown explicitly. An absent initializer is not a server default. The SDK does not recursively invoke DataAnnotations validation in `SendAsync`.

| Request class | Discriminator value from validation |
|---|---|
| `DecisionTreeClassifierJobSendRequestModel` | `DecisionTreeClassifier` |
| `DecisionTreeRegressorJobSendRequestModel` | `DecisionTreeRegressor` |
| `ExtraTreeClassifierJobSendRequestModel` | `ExtraTreeClassifier` |
| `ExtraTreeRegressorJobSendRequestModel` | `ExtraTreeRegressor` |

**Total concrete job request classes:** 4.

## 4. Example request and C# invocation

**Illustrative only:** replace the UUIDs, column names, file paths and keys with values from your actual model and input artifacts. The example is shaped to the SDK request contract; algorithm compatibility and runtime behavior are not tested.

Request type: `DecisionTreeClassifierJobSendRequestModel`.

```json
{
  "input": {
    "train_blob_id": "22222222-2222-4222-8222-222222222222",
    "test_blob_id": "33333333-3333-4333-8333-333333333333",
    "classifier_type": "DecisionTreeClassifier",
    "classifier_params": {
      "criterion": "gini",
      "splitter": "best",
      "random_state": 42
    },
    "feature_columns": [
      "feature_1",
      "feature_2"
    ],
    "file_format": "csv",
    "target_column": "target",
    "tree_artifacts": {
      "plot_max_depth": 3,
      "text_max_depth": 3,
      "dot_max_depth": null,
      "precision": 3,
      "filled": true,
      "rounded": true,
      "node_ids": false,
      "proportion": false,
      "fontsize": 10
    }
  },
  "output": {
    "name": "tree-example",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": [],
    "artifact_contract_version": "2.0"
  },
  "request_timeout_seconds": 300
}
```

The example JSON can be stored as `request.json`. With an already authenticated/configured `ParallelModelClient client` and a valid `Guid modelId`:

```csharp
using System.Text.Json;
using ParallelModel.Sdk.ML.Tree.Models.Requests;
 
DecisionTreeClassifierJobSendRequestModel request =
    JsonSerializer.Deserialize<DecisionTreeClassifierJobSendRequestModel>(
        await File.ReadAllTextAsync("request.json"))
    ?? throw new InvalidOperationException("Request JSON is null.");

JsonElement response = await client.TreeClient.SendAsync(
    modelId, request, computeSize, trainEncryptionKey, testEncryptionKey, outputEncryptionKey);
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

### `DecisionTreeClassifierJobSendRequestModel`

Source: `Models/Requests/DecisionTreeClassifierJobSendRequestModel.cs`.

#### `DecisionTreeClassifierJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `DecisionTreeClassifierInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelTreeOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `DecisionTreeClassifierInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `train_blob_id` | `TrainBlobId`: `Guid` | C# `required` | Training dataset blob identifier |
| `test_blob_id` | `TestBlobId`: `Guid` | C# `required` | Test dataset blob identifier |
| `classifier_type` | `ClassifierType`: `string` | C# `required`; `Required` | Algorithm/estimator discriminator |
| `classifier_params` | `ClassifierParams`: `DecisionTreeClassifierParamsModel` | C# `required` | Estimator-specific parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |
| `tree_artifacts` | `TreeArtifacts`: `DecisionTreeClassifierTreeArtifactsModel` | C# `required` | Tree artifacts. See the declared type and validation. |

#### `DecisionTreeClassifierParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `criterion` | `Criterion`: `string` | C# `required`; `Required` | Split quality criterion |
| `splitter` | `Splitter`: `string` | C# `required`; `Required` | Split strategy |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `DecisionTreeClassifierTreeArtifactsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `plot_max_depth` | `PlotMaxDepth`: `int` | C# `required` | Depth limit for tree plot |
| `text_max_depth` | `TextMaxDepth`: `int` | C# `required` | Depth limit for text tree representation |
| `dot_max_depth` | `DotMaxDepth`: `int?` | C# `required` | Depth limit for DOT representation |
| `precision` | `Precision`: `int` | C# `required` | Display precision |
| `filled` | `Filled`: `bool` | C# `required` | Whether tree nodes are filled |
| `rounded` | `Rounded`: `bool` | C# `required` | Whether tree nodes are rounded |
| `node_ids` | `NodeIds`: `bool` | C# `required` | Whether to display node identifiers |
| `proportion` | `Proportion`: `bool` | C# `required` | Whether to display proportions |
| `fontsize` | `Fontsize`: `int` | C# `required` | Font size for tree visualization |

**Explicit validation messages in source**

- train_blob_id must be a valid, non-empty GUID.
- test_blob_id must be a valid, non-empty GUID.
- Only DecisionTreeClassifier is supported.
- file_format must not be empty.
- target_column must not be empty.


### `DecisionTreeRegressorJobSendRequestModel`

Source: `Models/Requests/DecisionTreeRegressorJobSendRequestModel.cs`.

#### `DecisionTreeRegressorJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `DecisionTreeRegressorInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelTreeOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `DecisionTreeRegressorInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `train_blob_id` | `TrainBlobId`: `Guid` | C# `required` | Training dataset blob identifier |
| `test_blob_id` | `TestBlobId`: `Guid` | C# `required` | Test dataset blob identifier |
| `classifier_type` | `ClassifierType`: `string` | C# `required`; `Required` | Algorithm/estimator discriminator |
| `classifier_params` | `ClassifierParams`: `DecisionTreeRegressorParamsModel` | C# `required` | Estimator-specific parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |
| `tree_artifacts` | `TreeArtifacts`: `DecisionTreeRegressorTreeArtifactsModel` | C# `required` | Tree artifacts. See the declared type and validation. |

#### `DecisionTreeRegressorParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `criterion` | `Criterion`: `string` | C# `required`; `Required` | Split quality criterion |
| `splitter` | `Splitter`: `string` | C# `required`; `Required` | Split strategy |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `DecisionTreeRegressorTreeArtifactsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `plot_max_depth` | `PlotMaxDepth`: `int` | C# `required` | Depth limit for tree plot |
| `text_max_depth` | `TextMaxDepth`: `int` | C# `required` | Depth limit for text tree representation |
| `dot_max_depth` | `DotMaxDepth`: `int?` | C# `required` | Depth limit for DOT representation |
| `precision` | `Precision`: `int` | C# `required` | Display precision |
| `filled` | `Filled`: `bool` | C# `required` | Whether tree nodes are filled |
| `rounded` | `Rounded`: `bool` | C# `required` | Whether tree nodes are rounded |
| `node_ids` | `NodeIds`: `bool` | C# `required` | Whether to display node identifiers |
| `proportion` | `Proportion`: `bool` | C# `required` | Whether to display proportions |
| `fontsize` | `Fontsize`: `int` | C# `required` | Font size for tree visualization |

**Explicit validation messages in source**

- train_blob_id must be a valid, non-empty GUID.
- test_blob_id must be a valid, non-empty GUID.
- Only DecisionTreeRegressor is supported.
- file_format must not be empty.
- target_column must not be empty.


### `ExtraTreeClassifierJobSendRequestModel`

Source: `Models/Requests/ExtraTreeClassifierJobSendRequestModel.cs`.

#### `ExtraTreeClassifierJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `ExtraTreeClassifierInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelTreeOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `ExtraTreeClassifierInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `train_blob_id` | `TrainBlobId`: `Guid` | C# `required` | Training dataset blob identifier |
| `test_blob_id` | `TestBlobId`: `Guid` | C# `required` | Test dataset blob identifier |
| `classifier_type` | `ClassifierType`: `string` | C# `required`; `Required` | Algorithm/estimator discriminator |
| `classifier_params` | `ClassifierParams`: `ExtraTreeClassifierParamsModel` | C# `required` | Estimator-specific parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |
| `tree_artifacts` | `TreeArtifacts`: `ExtraTreeClassifierTreeArtifactsModel` | C# `required` | Tree artifacts. See the declared type and validation. |

#### `ExtraTreeClassifierParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `criterion` | `Criterion`: `string` | C# `required`; `Required` | Split quality criterion |
| `splitter` | `Splitter`: `string` | C# `required`; `Required` | Split strategy |
| `max_features` | `MaxFeatures`: `string` | C# `required`; `Required` | Max features. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `ExtraTreeClassifierTreeArtifactsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `plot_max_depth` | `PlotMaxDepth`: `int` | C# `required` | Depth limit for tree plot |
| `text_max_depth` | `TextMaxDepth`: `int` | C# `required` | Depth limit for text tree representation |
| `dot_max_depth` | `DotMaxDepth`: `int?` | C# `required` | Depth limit for DOT representation |
| `precision` | `Precision`: `int` | C# `required` | Display precision |
| `filled` | `Filled`: `bool` | C# `required` | Whether tree nodes are filled |
| `rounded` | `Rounded`: `bool` | C# `required` | Whether tree nodes are rounded |
| `node_ids` | `NodeIds`: `bool` | C# `required` | Whether to display node identifiers |
| `proportion` | `Proportion`: `bool` | C# `required` | Whether to display proportions |
| `fontsize` | `Fontsize`: `int` | C# `required` | Font size for tree visualization |

**Explicit validation messages in source**

- train_blob_id must be a valid, non-empty GUID.
- test_blob_id must be a valid, non-empty GUID.
- Only ExtraTreeClassifier is supported.
- file_format must not be empty.
- target_column must not be empty.


### `ExtraTreeRegressorJobSendRequestModel`

Source: `Models/Requests/ExtraTreeRegressorJobSendRequestModel.cs`.

#### `ExtraTreeRegressorJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `ExtraTreeRegressorInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelTreeOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `ExtraTreeRegressorInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `train_blob_id` | `TrainBlobId`: `Guid` | C# `required` | Training dataset blob identifier |
| `test_blob_id` | `TestBlobId`: `Guid` | C# `required` | Test dataset blob identifier |
| `classifier_type` | `ClassifierType`: `string` | C# `required`; `Required` | Algorithm/estimator discriminator |
| `classifier_params` | `ClassifierParams`: `ExtraTreeRegressorParamsModel` | C# `required` | Estimator-specific parameter object |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `target_column` | `TargetColumn`: `string` | C# `required`; `Required` | Target/label column |
| `tree_artifacts` | `TreeArtifacts`: `ExtraTreeRegressorTreeArtifactsModel` | C# `required` | Tree artifacts. See the declared type and validation. |

#### `ExtraTreeRegressorParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `criterion` | `Criterion`: `string` | C# `required`; `Required` | Split quality criterion |
| `splitter` | `Splitter`: `string` | C# `required`; `Required` | Split strategy |
| `max_features` | `MaxFeatures`: `double` | C# `required` | Max features. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `ExtraTreeRegressorTreeArtifactsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `plot_max_depth` | `PlotMaxDepth`: `int` | C# `required` | Depth limit for tree plot |
| `text_max_depth` | `TextMaxDepth`: `int` | C# `required` | Depth limit for text tree representation |
| `dot_max_depth` | `DotMaxDepth`: `int?` | C# `required` | Depth limit for DOT representation |
| `precision` | `Precision`: `int` | C# `required` | Display precision |
| `filled` | `Filled`: `bool` | C# `required` | Whether tree nodes are filled |
| `rounded` | `Rounded`: `bool` | C# `required` | Whether tree nodes are rounded |
| `node_ids` | `NodeIds`: `bool` | C# `required` | Whether to display node identifiers |
| `proportion` | `Proportion`: `bool` | C# `required` | Whether to display proportions |
| `fontsize` | `Fontsize`: `int` | C# `required` | Font size for tree visualization |

**Explicit validation messages in source**

- train_blob_id must be a valid, non-empty GUID.
- test_blob_id must be a valid, non-empty GUID.
- Only ExtraTreeRegressor is supported.
- file_format must not be empty.
- target_column must not be empty.


### `IParallelModelTreeSendRequest`

Source: `Models/Requests/IParallelModelTreeSendRequest.cs`.

- `IParallelModelTreeSendRequest`: no JSON-annotated auto-properties declared in this class.

Interface declaration:
```csharp
public interface IParallelModelTreeSendRequest { }
```


### `ParallelModelTreeOutputModel`

Source: `Models/Requests/ParallelModelTreeOutputModel.cs`.

#### `ParallelModelTreeOutputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `name` | `Name`: `string` | C# `required`; `Required` | Output name |
| `description` | `Description`: `string?` | Not C# `required` | Output description |
| `record_type` | `RecordType`: `string` | Not C# `required`; Default `"Generic"` | Storage record type |
| `access_tier` | `AccessTier`: `string` | Not C# `required`; Default `"Hot"` | Storage access tier |
| `tags` | `Tags`: `List<string>` | Not C# `required`; Default `[]` | Output tags |
| `artifact_contract_version` | `ArtifactContractVersion`: `string` | Not C# `required`; Default `"2.0"` | Requested artifact contract version |


## 6. Response models and decoding

No dedicated response DTOs are included in this archive. JSON operations return a cloned `JsonElement`; the server response fields cannot be established from these client files alone. Binary download operations, if present, return bytes or write to a stream.

## 7. Client-side validation and transport

- Non-empty model UUIDs are checked before constructing routes. Job and blob UUIDs are checked where used.
- Null send requests are rejected by `ArgumentNullException.ThrowIfNull`.
- Encryption key errors and invalid required route/query values raise `ParallelModelConfigurationException`.
- The shared client applies a linked HTTP timeout and caller cancellation token; this is separate from the request payload timeout.
- The shared transport attaches authentication, may refresh once on HTTP 401 if configured, and raises API errors for unsuccessful HTTP responses before the module receives a success payload.
- Malformed response JSON may raise `JsonException` or `ParallelModelResponseDecodeException`, depending on the parser.
- The request DTO validation messages listed above describe model validation, not automatic enforcement by the send method.

## 8. Verification and limitations

- Reviewed `Tree(7).zip` and its 7 C# files; source paths and declarations are listed in the references above.
- REST routes, method signatures, header names, return types and field attributes were extracted from the provided SDK source. Across the source files, 100 JSON-annotated property declarations were identified.
- The representative request was statically checked for declared JSON field names and presence of C# `required` fields; it is generated from the contract; no original controller or job/send example JSON was present in this module archive, so controller parity and original example parity cannot be asserted.
- No server calls, compilation, integration tests, artifact-content checks or algorithm execution were performed.
- This documentation does not modify the SDK source files or archives.
