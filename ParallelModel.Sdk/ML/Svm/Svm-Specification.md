# ParallelModel .NET SDK — SVM Module Specification

## 1. Purpose and authoritative sources

Generate or maintain the SVM module in `ParallelModel.Sdk.ML.Svm`. It is a thin HTTP client with strongly typed request envelopes, not a local SVM implementation. Use the existing shared `ParallelModelClient` for authentication, transport, serialization, timeouts and error handling.

Sources: `SvmController.cs` (routes and endpoint requirements), `Svm-Contract.zip` (public request schema and validation), `job-send-v1.zip` (eight public examples), `NeuralNetwork(3).zip` (SDK conventions), `ML-SDK-Module-Generation(1).md` (general generation rules), and `Svm-SDK.zip` (generated implementation). Controller takes precedence for HTTP behavior; active contracts take precedence for fields and validation; examples cross-check the wire format. Do not infer additional scikit-learn parameters.

## 2. File structure

```text
ParallelModel.Sdk/
└── ML/
    └── Svm/
        ├── ParallelModelSvmClient.cs
        └── Models/Requests/
            ├── IParallelModelSvmSendRequest.cs
            ├── ParallelModelSvmOutputModel.cs
            ├── L1MinCJobSendRequestModel.cs
            ├── LinearSVCJobSendRequestModel.cs
            ├── LinearSVRJobSendRequestModel.cs
            ├── NuSVCJobSendRequestModel.cs
            ├── NuSVRJobSendRequestModel.cs
            ├── OneClassSVMJobSendRequestModel.cs
            ├── SVCJobSendRequestModel.cs
            └── SVRJobSendRequestModel.cs
```

Use `ParallelModel.Sdk.ML.Svm` for the client and `ParallelModel.Sdk.ML.Svm.Models.Requests` for models. All eight request models implement the empty public marker `IParallelModelSvmSendRequest`. Use sealed classes, explicit types, descriptive variable names, `get; init;`, and explicit `JsonPropertyName` attributes. Do not create typed response DTOs or duplicate transport services.

## 3. Algorithm mapping

| Contract / SDK model prefix | Exact classifier_type | Nested input model | target_column | Example file |
|---|---|---|---|---|
| L1MinC | `l1_min_c` | L1MinCInputModel | Required | l1_min_c-request.json |
| LinearSVC | `LinearSVC` | LinearSVCInputModel | Required | LinearSVC-request.json |
| LinearSVR | `LinearSVR` | LinearSVRInputModel | Required | LinearSVR-request.json |
| NuSVC | `NuSVC` | NuSVCInputModel | Required | NuSVC-request.json |
| NuSVR | `NuSVR` | NuSVRInputModel | Required | NuSVR-request.json |
| OneClassSVM | `OneClassSVM` | OneClassSVMInputModel | Nullable, optional | OneClassSVM-request.json |
| SVC | `SVC` | SVCInputModel | Required | SVC-request.json |
| SVR | `SVR` | SVRInputModel | Required | SVR-request.json |

For each prefix, map `<Prefix>JobSendRequestContract` to `<Prefix>JobSendRequestModel`. Preserve case-sensitive ordinal discriminator validation. All eight use `JsonElement` for classifier parameters; do not create typed algorithm parameter classes. All eight examples use an empty JSON object `{}`. This is an example, not proof that every arbitrary parameter is accepted by the worker.

## 4. Request schema

### Root

| JSON | C# property | Type | Requirement/default |
|---|---|---|---|
| input | Input | Algorithm-specific nested input class | required, `[Required]` |
| output | Output | ParallelModelSvmOutputModel | required, `[Required]` |
| request_timeout_seconds | RequestTimeoutSeconds | int | 300; `[Range(1, int.MaxValue)]` |

### Input (all eight algorithms)

| JSON | C# property | Type | Requirement / validation |
|---|---|---|---|
| train_blob_id | TrainBlobId | Guid | required; non-empty GUID |
| test_blob_id | TestBlobId | Guid | required; non-empty GUID |
| classifier_type | ClassifierType | string | required, `[Required]`; exact algorithm discriminator |
| classifier_params | ClassifierParams | JsonElement | required, `[Required]` |
| feature_columns | FeatureColumns | List<string> | required, `[Required]` |
| file_format | FileFormat | string | required, `[Required]`; non-blank |
| target_column | TargetColumn | string / string? | required and non-blank except OneClassSVM, which is nullable and has no target validation |
| generate_graphs | GenerateGraphs | bool | required; no default in contract |

Do not add `input_blob_id`, evaluation settings, encryption keys, compute size, job ID or model ID to the public request body. Both train and test IDs are required even for OneClassSVM and l1_min_c. The examples use `csv`, but the contract does not establish a file-format whitelist. `[Required]` on the feature list does not establish a minimum list length. Do not invent extra validation rules. Each nested input implements `IValidatableObject` with the GUID, discriminator, file format and applicable target checks.

### Shared output

| JSON | C# property | Type | Requirement/default |
|---|---|---|---|
| name | Name | string | required, `[Required]` |
| description | Description | string? | optional |
| record_type | RecordType | string | `Generic` |
| access_tier | AccessTier | string | `Hot` |
| tags | Tags | List<string> | `[]` |
| artifact_contract_version | ArtifactContractVersion | string | `2.0` |

The eight public examples omit `artifact_contract_version`; retain the contract default. Sample tags, names and descriptions are not required fixed values.

## 5. Public request versus worker payload

The public HTTP body keeps `target_column` and `generate_graphs` inside `input`. Server `GetRootFields()` moves these into worker root fields and adds `evaluation = null`. The server `GetInput()` incorporates train/test encryption keys into the worker input. These are internal transformations: do not copy `GetInput()`, `GetRootFields()`, `[SvmType]`, `ISvmJobRequest`, or `[JsonIgnore]` server-only properties into the SDK. Commented-out evaluation members are inactive.

## 6. Client API

Base route: `api/v1/ml/model/{modelId:D}/svm/job`.

| SDK method | HTTP | Relative path | Query | Return |
|---|---|---|---|---|
| SendAsync<TRequest> | POST | /send | none | Task<JsonElement> |
| CancelAsync | POST | /{jobId:D}/cancel | none | Task<JsonElement> |
| StatusAsync | GET | /{jobId:D}/status | none | Task<JsonElement> |
| LogAsync | GET | /{jobId:D}/log | none | Task<JsonElement> |
| ResultAsync | GET | /{jobId:D}/result | eventType, fileName | Task<JsonElement> |
| ExtractAsync | POST | /{jobId:D}/artifact/extract | eventType, fileName | Task<JsonElement> |
| DownloadBytesAsync | GET | /{jobId:D}/artifact/{blobId:D}/download | none | Task<byte[]> |
| DownloadToStreamAsync | GET | same download route | none | Task |

Exact public signatures (all methods additionally take final optional `TimeSpan? timeout = null, CancellationToken cancellationToken = default`):

```csharp
Task<JsonElement> SendAsync<TRequest>(Guid modelId, TRequest request,
    string computeSize, string trainEncryptionKey, string testEncryptionKey,
    string outputEncryptionKey /*, timeout, cancellationToken */)
    where TRequest : class, IParallelModelSvmSendRequest;
Task<JsonElement> CancelAsync(Guid modelId, Guid jobId, string computeSize /*, ... */);
Task<JsonElement> StatusAsync(Guid modelId, Guid jobId, string computeSize /*, ... */);
Task<JsonElement> LogAsync(Guid modelId, Guid jobId, string computeSize /*, ... */);
Task<JsonElement> ResultAsync(Guid modelId, Guid jobId, string computeSize,
    string inputEncryptionKey, string eventType = "svm_blob_uploaded",
    string fileName = "result.json" /*, ... */);
Task<JsonElement> ExtractAsync(Guid modelId, Guid jobId, string fileName,
    string computeSize, string inputEncryptionKey, string outputEncryptionKey,
    string eventType = "svm_blob_uploaded" /*, ... */);
Task<byte[]> DownloadBytesAsync(Guid modelId, Guid jobId, Guid blobId,
    string computeSize, string inputEncryptionKey /*, ... */);
Task DownloadToStreamAsync(Guid modelId, Guid jobId, Guid blobId, Stream destination,
    string computeSize, string inputEncryptionKey /*, ... */);
```

The signatures above are API notation, not a standalone compilable class. The server defaults extraction filename to `model.joblib`; the SDK deliberately requires it explicitly. The controller declares an unused `blobId` argument on Send, but the route does not bind it: do not add it to SendAsync. Only Send sends a JSON body. Preserve singular `log` and camel-case query names `eventType`, `fileName`. The result and extraction controller calls pass an internal value of 120 to the job service; do not confuse it with the SDK HTTP timeout or request timeout.

## 7. Header mapping

| Operation | Compute size (SDK convention) | Input1 | Input2 | Output1 |
|---|---|---|---|---|
| Send | Yes | Train blob key | Test blob key | Job output key |
| Cancel | Yes | — | — | — |
| Status | Yes | — | — | — |
| Log | Yes | — | — | — |
| Result | Yes | Job output key | — | — |
| Extract | Yes | Job output key | — | Extracted blob key |
| Download | Yes | Extracted/requested blob key | — | — |

Exact header names:

```text
X-ParallelModel-Region
X-ParallelModel-Compute-Size
X-ParallelModel-Encryption-Key-Input1
X-ParallelModel-Encryption-Key-Input2
X-ParallelModel-Encryption-Key-Output1
```

Region and authentication are shared transport responsibilities; their actual implementation is not supplied. Only Send has the explicit server `[ComputeSize]` attribute; the SDK adds compute size to all operations for consistency. Validate non-blank compute size and trim it. Validate each encryption key as Base64 decoding to exactly 32 bytes; use `ParallelModelConfigurationException` without exposing secrets. Do not pass keys in request JSON.

## 8. Transport and response behavior

- Client is sealed, with private readonly `ParallelModelClient _client` and internal constructor.
- Use `GetAsync` and `PostAsync` with named arguments; pass `jsonPayload` only for Send. Use `ConfigureAwait(false)`.
- Validate non-empty route GUIDs and format them with `:D`. Validate non-blank event and filename query values. Reject null request and null/non-writable destination streams.
- Parse JSON using `JsonDocument.Parse`, clone `RootElement`, dispose the document. Preserve arrays and objects. Delegate HTTP error handling to shared transport.
- Binary downloads use `CreateTimeoutToken`, `SendCoreAsync`, `HttpMethod.Get`, `Accept: */*`, and either `ReadAsByteArrayAsync` or `CopyToAsync`. Dispose response and timeout source, not caller stream. Wrap HTTP content read interruptions in `ParallelModelTransportException` with SVM-specific message. Actual buffering behavior depends on shared transport.
- DataAnnotations and nested `IValidatableObject` are retained; generated SendAsync does not explicitly execute recursive request validation. Server uses `TryValidateModel`.

## 9. Response semantics from controller

| Operation | Successful response | Declared/implemented error behavior |
|---|---|---|
| Send | 200; status, job ID, topic, subscription, send request model | 400 invalid JSON/type or validation problem |
| Cancel | 200; cancelled status, job ID, topic, subscription | 404 not found; 409 already cancelled or cannot cancel |
| Status | 200; status, job ID, topic, subscription, dead-letter reason and description | Shared service/transport errors not enumerated here |
| Log | 200; array of timestamp/log entries | 404 if logs unavailable, including job status and message |
| Result | 200; JSON object | 400 declared; 404 result not found |
| Extract | 200; status, model ID, source blob ID, uploaded blob ID, filename, source path, source format, size bytes, upload status code | 404 declared |
| Download | 200; file stream with content type and filename | 404 when blob record not found |

Response contracts may include inherited fields and elapsed-time metadata. The underlying base response model definitions are not supplied; preserve raw JSON rather than guessing a complete response schema. A log 404 may be temporary; polling decisions belong to the caller, not this client. Download is by blob ID; extraction returns the uploaded blob ID to use for subsequent download.

## 10. Usage and workflow

1. Prepare separate train and test blobs with consistent feature columns and target data where required.
2. Instantiate the desired request model with the exact discriminator and parameter JSON.
3. Send the job with the train, test and output keys; read the returned job ID.
4. Poll status with bounded timeout; handle failure, cancellation and dead-letter details.
5. Retrieve logs using LogAsync; logs may not yet be available.
6. Retrieve result using the job output key and default `result.json` or an explicit supported filename.
7. Extract desired files by name using the job output key and chosen extracted-blob encryption key.
8. Download using the uploaded blob ID and the extracted-blob key. Cancellation is a separate operation.

Do not assume that every algorithm produces `model.joblib` or any particular artifact beyond what its actual result lists; the controller extraction default is not an artifact guarantee.

### C# request example

```csharp
SVCJobSendRequestModel svcJobSendRequestModel = new()
{
    Input = new SVCJobSendRequestModel.SVCInputModel
    {
        TrainBlobId = trainBlobId,
        TestBlobId = testBlobId,
        ClassifierType = "SVC",
        ClassifierParams = JsonSerializer.SerializeToElement(new { }),
        FeatureColumns = ["alcalinity_of_ash", "magnesium", "color_intensity",
            "hue", "od280/od315_of_diluted_wines"],
        FileFormat = "csv",
        TargetColumn = "target",
        GenerateGraphs = true
    },
    Output = new ParallelModelSvmOutputModel
    {
        Name = "SVC SVM training artifacts",
        Description = "SVM model, predictions, diagnostics and results.",
        RecordType = "Generic",
        AccessTier = "Hot",
        Tags = ["svm", "training"],
        ArtifactContractVersion = "2.0"
    },
    RequestTimeoutSeconds = 300
};

JsonElement parallelModelResponse = await parallelModelSvmClient.SendAsync(
    modelId: modelId,
    request: svcJobSendRequestModel,
    computeSize: computeSize,
    trainEncryptionKey: trainEncryptionKey,
    testEncryptionKey: testEncryptionKey,
    outputEncryptionKey: outputEncryptionKey,
    cancellationToken: cancellationToken);
```

This assumes the module client has been obtained through the root SDK registration and variables have been initialized. No root accessor name is assumed.

## 11. Exact supplied job-send examples

The following JSON examples are copied from the supplied archive. Replace the placeholder blob IDs with valid GUIDs at runtime. All examples omit the defaulted output artifact contract version.

### l1_min_c-request.json

```json
{
  "input": {
    "train_blob_id": "{{trainBlobId}}",
    "test_blob_id": "{{testBlobId}}",
    "classifier_type": "l1_min_c",
    "classifier_params": {},
    "feature_columns": [
      "alcalinity_of_ash",
      "magnesium",
      "color_intensity",
      "hue",
      "od280/od315_of_diluted_wines"
    ],
    "file_format": "csv",
    "target_column": "target",
    "generate_graphs": true
  },
  "request_timeout_seconds": 300,
  "output": {
    "name": "l1_min_c SVM training artifacts",
    "description": "SVM model, predictions, diagnostics and results.",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": [
      "svm",
      "training"
    ]
  }
}
```

### LinearSVC-request.json

```json
{
  "input": {
    "train_blob_id": "{{trainBlobId}}",
    "test_blob_id": "{{testBlobId}}",
    "classifier_type": "LinearSVC",
    "classifier_params": {},
    "feature_columns": [
      "alcalinity_of_ash",
      "magnesium",
      "color_intensity",
      "hue",
      "od280/od315_of_diluted_wines"
    ],
    "file_format": "csv",
    "target_column": "target",
    "generate_graphs": true
  },
  "request_timeout_seconds": 300,
  "output": {
    "name": "LinearSVC SVM training artifacts",
    "description": "SVM model, predictions, diagnostics and results.",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": [
      "svm",
      "training"
    ]
  }
}
```

### LinearSVR-request.json

```json
{
  "input": {
    "train_blob_id": "{{trainBlobId}}",
    "test_blob_id": "{{testBlobId}}",
    "classifier_type": "LinearSVR",
    "classifier_params": {},
    "feature_columns": [
      "alcalinity_of_ash",
      "magnesium",
      "color_intensity",
      "hue",
      "od280/od315_of_diluted_wines"
    ],
    "file_format": "csv",
    "target_column": "target",
    "generate_graphs": true
  },
  "request_timeout_seconds": 300,
  "output": {
    "name": "LinearSVR SVM training artifacts",
    "description": "SVM model, predictions, diagnostics and results.",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": [
      "svm",
      "training"
    ]
  }
}
```

### NuSVC-request.json

```json
{
  "input": {
    "train_blob_id": "{{trainBlobId}}",
    "test_blob_id": "{{testBlobId}}",
    "classifier_type": "NuSVC",
    "classifier_params": {},
    "feature_columns": [
      "alcalinity_of_ash",
      "magnesium",
      "color_intensity",
      "hue",
      "od280/od315_of_diluted_wines"
    ],
    "file_format": "csv",
    "target_column": "target",
    "generate_graphs": true
  },
  "request_timeout_seconds": 300,
  "output": {
    "name": "NuSVC SVM training artifacts",
    "description": "SVM model, predictions, diagnostics and results.",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": [
      "svm",
      "training"
    ]
  }
}
```

### NuSVR-request.json

```json
{
  "input": {
    "train_blob_id": "{{trainBlobId}}",
    "test_blob_id": "{{testBlobId}}",
    "classifier_type": "NuSVR",
    "classifier_params": {},
    "feature_columns": [
      "alcalinity_of_ash",
      "magnesium",
      "color_intensity",
      "hue",
      "od280/od315_of_diluted_wines"
    ],
    "file_format": "csv",
    "target_column": "target",
    "generate_graphs": true
  },
  "request_timeout_seconds": 300,
  "output": {
    "name": "NuSVR SVM training artifacts",
    "description": "SVM model, predictions, diagnostics and results.",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": [
      "svm",
      "training"
    ]
  }
}
```

### OneClassSVM-request.json

```json
{
  "input": {
    "train_blob_id": "{{trainBlobId}}",
    "test_blob_id": "{{testBlobId}}",
    "classifier_type": "OneClassSVM",
    "classifier_params": {},
    "feature_columns": [
      "alcalinity_of_ash",
      "magnesium",
      "color_intensity",
      "hue",
      "od280/od315_of_diluted_wines"
    ],
    "file_format": "csv",
    "target_column": null,
    "generate_graphs": true
  },
  "request_timeout_seconds": 300,
  "output": {
    "name": "OneClassSVM SVM training artifacts",
    "description": "SVM model, predictions, diagnostics and results.",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": [
      "svm",
      "training"
    ]
  }
}
```

### SVC-request.json

```json
{
  "input": {
    "train_blob_id": "{{trainBlobId}}",
    "test_blob_id": "{{testBlobId}}",
    "classifier_type": "SVC",
    "classifier_params": {},
    "feature_columns": [
      "alcalinity_of_ash",
      "magnesium",
      "color_intensity",
      "hue",
      "od280/od315_of_diluted_wines"
    ],
    "file_format": "csv",
    "target_column": "target",
    "generate_graphs": true
  },
  "request_timeout_seconds": 300,
  "output": {
    "name": "SVC SVM training artifacts",
    "description": "SVM model, predictions, diagnostics and results.",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": [
      "svm",
      "training"
    ]
  }
}
```

### SVR-request.json

```json
{
  "input": {
    "train_blob_id": "{{trainBlobId}}",
    "test_blob_id": "{{testBlobId}}",
    "classifier_type": "SVR",
    "classifier_params": {},
    "feature_columns": [
      "alcalinity_of_ash",
      "magnesium",
      "color_intensity",
      "hue",
      "od280/od315_of_diluted_wines"
    ],
    "file_format": "csv",
    "target_column": "target",
    "generate_graphs": true
  },
  "request_timeout_seconds": 300,
  "output": {
    "name": "SVR SVM training artifacts",
    "description": "SVM model, predictions, diagnostics and results.",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": [
      "svm",
      "training"
    ]
  }
}
```

## 12. Verification and integration checklist

### Source review

- Eight active request contracts, eight example JSONs and eight generated algorithm models are present.
- All examples use `classifier_params: {}`; OneClassSVM alone uses a null target. Preserve JsonElement and nullable target behavior.
- All examples omit artifact contract version; contract defaults to 2.0. This is an expected difference, not a conflict.
- No evaluation object is active in the public contracts; internal worker evaluation is null.
- Controller extraction default and SDK explicit filename requirement differ intentionally.
- Compute-size header is sent by the SDK for every method but explicitly required by the controller attribute only on Send.

### Required tests before release (not executed here)

- Build the full SDK and register Svm using its existing root client/facade convention.
- Serialize all eight requests with real GUIDs; compare JSON property names, nesting, values, null behavior and defaults with source examples.
- Verify invalid GUID, discriminator, file-format and target behavior; distinguish server validation from local validation.
- Mock all seven HTTP endpoints and both binary SDK methods; verify verbs, route GUID formatting, query spelling, body presence, key routing and compute header.
- Test invalid Base64, wrong decoded key length, missing compute size, null request, non-writable stream and cancellation.
- Verify log arrays, error propagation, response lifetime, result/extract key separation and binary content integrity.
- Run live send/status/log/result/extract/download and a separate cancellation test using suitable data for each algorithm. Do not treat the common wine feature example as proof of suitability for every task.

### Limitations

This specification documents the supplied sources and generated module. The complete SDK project, root registration, shared serializer configuration, shared transport implementation and worker algorithm implementations were not supplied. Compilation, runtime serialization, actual worker parameter acceptance and live integration remain unverified. No additional scikit-learn fields or unsupported routes have been inferred.
