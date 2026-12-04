# Predict SDK specification

**Module:** Prediction  
**Source archive:** `Predict` (3 C# files)  
**Namespace:** `ParallelModel.Sdk.ML.Predict`  
**Client:** `ParallelModelPredictClient` via `ParallelModelClient.PredictClient`

## 1. Purpose and scope

Submit model inference against a stored model blob and named input rows. The SDK returns the JSON response directly; this client has no job-management operations.

This document describes the supplied C# SDK snapshot, not a newly proposed server contract. It follows the verification-oriented structure of `Cluster-Specification.md`. The examples below are newly constructed from the source declarations; there were no separate JSON/job example files or server controllers in this module archive. The SDK root client supplied earlier was used to confirm client registration and shared transport behavior.

## 2. Client operations and REST routes

All paths below are relative to the configured **Core API** base URI. The base path is `api/v1/ml/model/{modelId}/predict`. The shared SDK attaches a bearer access token and the `X-ParallelModel-Region` header.

| SDK operation | HTTP | Relative route | Return type |
|---|---|---|---|
| `SendAsync` | POST | `api/v1/ml/model/{modelId}/predict` | `Task<JsonElement>` |

### Method signatures

```csharp
public async Task<JsonElement> SendAsync<TRequest>(
    Guid modelId,
    TRequest request,
    string modelEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
    where TRequest : class, IParallelModelPredictSendRequest;
```

### Headers and input arity

| Operation | Compute size | Input1 key | Input2 key | Output1 key |
|---|---|---|---|---|
| Send | — | Model key | — | — |

Exact header names declared by the client:

- `X-ParallelModel-Encryption-Key-Input1`

Encryption keys passed through header parameters must be non-empty valid Base64 strings that decode to exactly 32 bytes. Treat keys as secrets and do not log them.

### Result, extraction and download defaults

Prediction returns a `JsonElement` parsed from the POST response. This client exposes no separate status, cancellation, result, extraction or download operation.

## 3. Request contracts and algorithm identifiers

The tables report the C# declarations: `required` is a C# initialization requirement, `[Required]` and other attributes are DataAnnotations, and nullable types are shown explicitly. An absent initializer is not a server default. The SDK does not recursively invoke DataAnnotations validation in `SendAsync`.

| Request class | Discriminator value from validation |
|---|---|
| `PredictJobSendRequestModel` | `inference_type`: `Auto`, `Predict`, `PredictProba`, `DecisionFunction`, `Transform` |

**Total concrete job request classes:** 1.

## 4. Example request and C# invocation

**Illustrative only:** replace the UUIDs, column names, file paths and keys with values from your actual model and input artifacts. The example is shaped to the SDK request contract; algorithm compatibility and runtime behavior are not tested.

Request type: `PredictJobSendRequestModel`.

```json
{
  "input": {
    "model_blob_id": "22222222-2222-4222-8222-222222222222",
    "input_values": [
      {
        "feature_1": 0.2,
        "feature_2": 0.4
      }
    ],
    "inference_type": "Predict",
    "feature_columns": [
      "feature_1",
      "feature_2"
    ],
    "data_type": "numeric",
    "input_layout": "auto"
  },
  "request_timeout_seconds": 200
}
```

The example JSON can be stored as `request.json`. With an already authenticated/configured `ParallelModelClient client` and a valid `Guid modelId`:

```csharp
using System.Text.Json;
using ParallelModel.Sdk.ML.Predict.Models.Requests;
 
PredictJobSendRequestModel request =
    JsonSerializer.Deserialize<PredictJobSendRequestModel>(
        await File.ReadAllTextAsync("request.json"))
    ?? throw new InvalidOperationException("Request JSON is null.");

JsonElement response = await client.PredictClient.SendAsync(
    modelId, request, modelEncryptionKey);
```

The model encryption key is supplied by the caller, not embedded in the example. Prediction has no compute-size argument.

## 5. Complete request field reference

Each declaration below is grouped by source file and model class. Empty parameter classes serialize as empty objects when instantiated.

### `IParallelModelPredictSendRequest`

Source: `Models/Requests/IParallelModelPredictSendRequest.cs`.

- `IParallelModelPredictSendRequest`: no JSON-annotated auto-properties declared in this class.

Interface declaration:
```csharp
public interface IParallelModelPredictSendRequest { }
```


### `PredictJobSendRequestModel`

Source: `Models/Requests/PredictJobSendRequestModel.cs`.

#### `PredictJobSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `model_id` | `ModelId`: `Guid?` | Not C# `required` | Model identifier |
| `request_id` | `RequestId`: `Guid?` | Not C# `required` | Request identifier |
| `input` | `Input`: `PredictInputModel` | C# `required`; `Required` | Input configuration object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int` | Not C# `required`; `Range(1, 3600)`; Default `200` | Worker request timeout in seconds; distinct from SDK HTTP timeout |

#### `PredictInputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `model_blob_id` | `ModelBlobId`: `Guid` | C# `required`; `Required` | Stored model blob identifier |
| `model_file_path` | `ModelFilePath`: `string?` | Not C# `required` | Optional model file path |
| `input_values` | `InputValues`: `List<Dictionary<string, JsonElement>>` | C# `required`; `Required`; `MinLength(1)` | Input rows keyed by feature name |
| `inference_type` | `InferenceType`: `string` | C# `required`; `Required` | Requested inference operation |
| `feature_columns` | `FeatureColumns`: `List<string>` | C# `required`; `Required`; `MinLength(1)` | Feature column names |
| `data_type` | `DataType`: `string` | C# `required`; `Required` | Input data type |
| `input_layout` | `InputLayout`: `string` | Not C# `required`; `Required`; Default `"auto"` | Inference input layout |

**Explicit validation messages in source**

- model_blob_id must be a valid, non-empty GUID.
- Unsupported inference_type.
- data_type must be numeric or text.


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

- Reviewed `Predict(6).zip` and its 3 C# files; source paths and declarations are listed in the references above.
- REST routes, method signatures, header names, return types and field attributes were extracted from the provided SDK source. Across the source files, 11 JSON-annotated property declarations were identified.
- The representative request was statically checked for declared JSON field names and presence of C# `required` fields; it is generated from the contract; no original controller or job/send example JSON was present in this module archive, so controller parity and original example parity cannot be asserted.
- No server calls, compilation, integration tests, artifact-content checks or algorithm execution were performed.
- This documentation does not modify the SDK source files or archives.
