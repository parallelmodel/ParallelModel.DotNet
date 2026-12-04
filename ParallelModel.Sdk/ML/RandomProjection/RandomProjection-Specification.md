# RandomProjection SDK specification

**Module:** Random projection  
**Source archive:** `RandomProjection` (5 C# files)  
**Namespace:** `ParallelModel.Sdk.ML.RandomProjection`  
**Client:** `ParallelModelRandomProjectionClient` via `ParallelModelClient.RandomProjectionClient`

## 1. Purpose and scope

Submit Gaussian or sparse random projection using a single input blob, feature columns, projection parameters and evaluation settings.

This document describes the supplied C# SDK snapshot, not a newly proposed server contract. It follows the verification-oriented structure of `Cluster-Specification.md`. The examples below are newly constructed from the source declarations; there were no separate JSON/job example files or server controllers in this module archive. The SDK root client supplied earlier was used to confirm client registration and shared transport behavior.

## 2. Client operations and REST routes

All paths below are relative to the configured **Core API** base URI. The base path is `api/v1/ml/model/{modelId}/random-projection/job`. The shared SDK attaches a bearer access token and the `X-ParallelModel-Region` header.

| SDK operation | HTTP | Relative route | Return type |
|---|---|---|---|
| `SendAsync` | POST | `api/v1/ml/model/{modelId}/random-projection/job/send` | `Task<JsonElement>` |
| `CancelAsync` | POST | `api/v1/ml/model/{modelId}/random-projection/job/{jobId}/cancel` | `Task<JsonElement>` |
| `StatusAsync` | GET | `api/v1/ml/model/{modelId}/random-projection/job/{jobId}/status` | `Task<JsonElement>` |
| `LogAsync` | GET | `api/v1/ml/model/{modelId}/random-projection/job/{jobId}/log` | `Task<JsonElement>` |
| `ResultAsync` | GET | `api/v1/ml/model/{modelId}/random-projection/job/{jobId}/result` | `Task<JsonElement>` |
| `ExtractAsync` | POST | `api/v1/ml/model/{modelId}/random-projection/job/{jobId}/artifact/extract` | `Task<JsonElement>` |
| `DownloadBytesAsync` | GET | `api/v1/ml/model/{modelId}/random-projection/job/{jobId}/artifact/{blobId}/download` | `Task<byte[]>` |
| `DownloadToStreamAsync` | GET | `api/v1/ml/model/{modelId}/random-projection/job/{jobId}/artifact/{blobId}/download` | `Task` |

### Method signatures

```csharp
public async Task<JsonElement> SendAsync<TRequest>(
    Guid modelId,
    TRequest request,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
    where TRequest : class, IParallelModelRandomProjectionSendRequest;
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
    string eventType = "random_projection_blob_uploaded",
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
    string eventType = "random_projection_blob_uploaded",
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

- Result: `eventType = "random_projection_blob_uploaded"`, `fileName = "result.json"`.
- Extract: `eventType = "random_projection_blob_uploaded"`; the caller must supply `fileName`. Both query keys are camel-case.
- Download: caller supplies the artifact blob UUID and its encryption key; sends `Accept: */*`. The stream overload writes to a caller-owned writable stream.

## 3. Request contracts and algorithm identifiers

The tables report the C# declarations: `required` is a C# initialization requirement, `[Required]` and other attributes are DataAnnotations, and nullable types are shown explicitly. An absent initializer is not a server default. The SDK does not recursively invoke DataAnnotations validation in `SendAsync`.

| Request class | Discriminator value from validation |
|---|---|
| `GaussianRandomProjectionJobSendRequestModel` | `GaussianRandomProjection` |
| `SparseRandomProjectionJobSendRequestModel` | `SparseRandomProjection` |

**Total concrete job request classes:** 2.

## 4. Example request and C# invocation

**Illustrative only:** replace the UUIDs, column names, file paths and keys with values from your actual model and input artifacts. The example is shaped to the SDK request contract; algorithm compatibility and runtime behavior are not tested.

Request type: `GaussianRandomProjectionJobSendRequestModel`.

```json
{
  "input": {
    "input_blob_id": "22222222-2222-4222-8222-222222222222",
    "feature_columns": [
      "feature_1",
      "feature_2"
    ],
    "file_format": "csv",
    "classifier_type": "GaussianRandomProjection",
    "classifier_params": {
      "n_components": 1,
      "eps": 0.1,
      "compute_inverse_components": false,
      "random_state": 42
    },
    "data_type": "numeric",
    "evaluation": {
      "test_size": 0.2,
      "random_state": 42,
      "shuffle": true
    },
    "generate_graphs": false
  },
  "output": {
    "name": "randomprojection-example",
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
using ParallelModel.Sdk.ML.RandomProjection.Models.Requests;
 
GaussianRandomProjectionJobSendRequestModel request =
    JsonSerializer.Deserialize<GaussianRandomProjectionJobSendRequestModel>(
        await File.ReadAllTextAsync("request.json"))
    ?? throw new InvalidOperationException("Request JSON is null.");

JsonElement response = await client.RandomProjectionClient.SendAsync(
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

### `GaussianRandomProjectionJobSendRequestModel`

Source: `Models/Requests/GaussianRandomProjectionJobSendRequestModel.cs`.

#### `GaussianRandomProjectionJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `GaussianRandomProjectionInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelRandomProjectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `GaussianRandomProjectionInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `classifier_type` | `ClassifierType`: `string` | C# `required`; `Required` | Algorithm/estimator discriminator |
| `classifier_params` | `ClassifierParams`: `GaussianRandomProjectionParamsModel` | C# `required`; `Required` | Estimator-specific parameter object |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `evaluation` | `Evaluation`: `GaussianRandomProjectionEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `GaussianRandomProjectionParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_components` | `NComponents`: `JsonElement` | C# `required` | Number of projected components or other supported representation |
| `eps` | `Eps`: `double` | C# `required` | Projection error tolerance |
| `compute_inverse_components` | `ComputeInverseComponents`: `bool` | C# `required` | Whether to compute inverse components |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `GaussianRandomProjectionEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only GaussianRandomProjection is supported.
- file_format must not be empty.


### `IParallelModelRandomProjectionSendRequest`

Source: `Models/Requests/IParallelModelRandomProjectionSendRequest.cs`.

- `IParallelModelRandomProjectionSendRequest`: no JSON-annotated auto-properties declared in this class.

Interface declaration:
```csharp
public interface IParallelModelRandomProjectionSendRequest { }
```


### `ParallelModelRandomProjectionOutputModel`

Source: `Models/Requests/ParallelModelRandomProjectionOutputModel.cs`.

#### `ParallelModelRandomProjectionOutputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `name` | `Name`: `string` | C# `required`; `Required` | Output name |
| `description` | `Description`: `string?` | Not C# `required` | Output description |
| `record_type` | `RecordType`: `string` | Not C# `required`; Default `"Generic"` | Storage record type |
| `access_tier` | `AccessTier`: `string` | Not C# `required`; Default `"Hot"` | Storage access tier |
| `tags` | `Tags`: `List<string>` | Not C# `required`; Default `[]` | Output tags |


### `SparseRandomProjectionJobSendRequestModel`

Source: `Models/Requests/SparseRandomProjectionJobSendRequestModel.cs`.

#### `SparseRandomProjectionJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `SparseRandomProjectionInputModel` | C# `required`; `Required` | Input configuration object |
| `output` | `Output`: `ParallelModelRandomProjectionOutputModel` | C# `required`; `Required` | Output metadata object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, int.MaxValue)`; Default `300` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `SparseRandomProjectionInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input_blob_id` | `InputBlobId`: `Guid` | C# `required`; `Required` | Existing input data blob identifier |
| `classifier_type` | `ClassifierType`: `string` | C# `required`; `Required` | Algorithm/estimator discriminator |
| `classifier_params` | `ClassifierParams`: `SparseRandomProjectionParamsModel` | C# `required`; `Required` | Estimator-specific parameter object |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required` | Feature column names |
| `file_format` | `FileFormat`: `string` | C# `required`; `Required` | Input data file format |
| `evaluation` | `Evaluation`: `SparseRandomProjectionEvaluationModel` | C# `required`; `Required` | Evaluation configuration |
| `generate_graphs` | `GenerateGraphs`: `bool` | C# `required` | Whether to request graph generation |

#### `SparseRandomProjectionParamsModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `n_components` | `NComponents`: `JsonElement` | C# `required` | Number of projected components or other supported representation |
| `eps` | `Eps`: `double` | C# `required` | Projection error tolerance |
| `density` | `Density`: `string` | C# `required`; `Required` | Density. See the declared type and validation. |
| `dense_output` | `DenseOutput`: `bool` | C# `required` | Dense output. See the declared type and validation. |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |

#### `SparseRandomProjectionEvaluationModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `test_size` | `TestSize`: `double` | C# `required` | Test partition size |
| `random_state` | `RandomState`: `int` | C# `required` | Random seed |
| `shuffle` | `Shuffle`: `bool` | C# `required` | Whether to shuffle data |

**Explicit validation messages in source**

- input_blob_id must be a valid, non-empty GUID.
- Only SparseRandomProjection is supported.
- file_format must not be empty.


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

- Reviewed `RandomProjection(1).zip` and its 5 C# files; source paths and declarations are listed in the references above.
- REST routes, method signatures, header names, return types and field attributes were extracted from the provided SDK source. Across the source files, 42 JSON-annotated property declarations were identified.
- The representative request was statically checked for declared JSON field names and presence of C# `required` fields; it is generated from the contract; no original controller or job/send example JSON was present in this module archive, so controller parity and original example parity cannot be asserted.
- No server calls, compilation, integration tests, artifact-content checks or algorithm execution were performed.
- This documentation does not modify the SDK source files or archives.
