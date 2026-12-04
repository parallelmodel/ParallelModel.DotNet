# ParallelModel .NET SDK — ML Module Generation Specification

## 1. Purpose

Use this document as a reusable instruction when generating or updating any ML module in `ParallelModel.Sdk`. Follow the existing NeuralNetwork SDK module as an architectural reference, but derive the target module's actual API surface and request schemas from its own controller, contracts and public `job/send` JSON examples.

The generated SDK must be a strongly typed request layer and a thin HTTP client over the existing `ParallelModelClient`. Do not implement ML algorithms or server-side job orchestration inside the SDK.

## 2. Required source files

| Source | Extract | Do not copy blindly |
|---|---|---|
| Existing SDK module | Folder layout, naming, method signatures, transport integration, header helpers, validation, JSON parsing and download patterns | Previous module's routes, algorithm names, event types or error messages |
| `<Module>Controller.cs` | API version, base route, HTTP verbs, action routes, route/query/body bindings, query defaults, encryption attributes, compute attributes, response types and status codes | Server services, persistence, authorization implementation, internal job execution |
| Request contracts | Supported algorithms, discriminator strings, public JSON properties, C# types, nesting, required/nullable rules, defaults, validation attributes and `IValidatableObject` rules | `[JsonIgnore]` server properties, resolver attributes, `GetInput()`, `GetRootFields()`, internal encryption handling |
| Response contracts | Response structure, success/error semantics, artifact metadata | Separate typed response DTOs when the SDK intentionally returns `JsonElement` |
| `job/send` request JSON files | Actual public request shape, property spelling and casing, discriminator values, nested parameters, representative values, output configuration | Placeholder IDs as literal GUIDs, sample values as mandatory defaults, unsupported fields |

### Source precedence

- Controller is authoritative for HTTP operations, route/query parameters and endpoint-specific requirements.
- Active request contracts are authoritative for supported public fields, types, requiredness, defaults and validation.
- Job-send JSONs are examples of the public wire format; use them to cross-check serialization, not to replace the contract.
- Existing SDK is authoritative for project conventions, subject to the target controller and contracts.
- If sources disagree, record the exact conflict. Do not invent a reconciliation or silently add/remove fields. Ignore commented-out contract members unless another active source establishes that they are supported.

## 3. Module naming and folder structure

Let `<Module>` be the PascalCase module name, `<module-route>` its exact controller route segment, and `<Algorithm>` the exact supported algorithm name.

```text
ParallelModel.Sdk/
└── ML/
    └── <Module>/
        ├── ParallelModel<Module>Client.cs
        └── Models/
            └── Requests/
                ├── IParallelModel<Module>SendRequest.cs
                ├── ParallelModel<Module>OutputModel.cs
                ├── <Algorithm1>JobSendRequestModel.cs
                ├── <Algorithm2>JobSendRequestModel.cs
                └── ...
```

Namespaces:

```csharp
namespace ParallelModel.Sdk.ML.<Module>;
namespace ParallelModel.Sdk.ML.<Module>.Models.Requests;
```

The namespace placeholders above are illustrative, not compilable code. Preserve the actual controller route; do not derive it solely from PascalCase (e.g. `NeuralNetwork` → `neural-network`). Generate one request file per supported algorithm, a module-specific marker interface, one shared output model if the contracts share it, and one module client. Do not generate extra response folders or services unless required by the target SDK conventions.

## 4. Request model generation

### 4.1 Marker interface

```csharp
public interface IParallelModel<Module>SendRequest { }
```

Replace `<Module>` with the actual name. This is an empty marker, not a copy of the server request interface. All algorithm-specific send models implement it.

### 4.2 Algorithm-specific models

For each active `<Algorithm>JobSendRequestContract`, create `<Algorithm>JobSendRequestModel`.

- Use `public sealed class`, PascalCase C# properties, `get; init;`, and explicit `[JsonPropertyName("...")]` matching the public API.
- Preserve exact root and nested structure; typically `input`, `output`, `request_timeout_seconds`.
- Nest algorithm-specific input and parameter classes inside the request model, following the reference SDK.
- Preserve required members, nullable types, numeric widths, collections, default values, validation attributes and active validation logic from the contract.
- Preserve the exact discriminator property and value (`classifier_type`, or whatever the target contract uses). Do not assume every module uses classifiers.
- Use the contract's actual names for nested model classes where practical.
- Do not add undocumented algorithm parameters from scikit-learn or other upstream libraries.

### 4.3 Public request vs internal worker payload

The SDK sends the **public HTTP request**, not the message built for the worker.

For example, NeuralNetwork's MLP contracts accept `input.target_column`, but the server's `GetRootFields()` moves it into the worker payload root. The SDK must keep it inside `input`. The same server method adds `evaluation = null`; this does not mean the SDK should serialize an evaluation property.

Do not copy `GetInput()`, `GetRootFields()`, `[NeuralNetworkType(...)]` or equivalent resolver attributes, or `[JsonIgnore]` server-only compute/encryption members. Encryption keys and compute size belong in HTTP headers where the controller specifies them.

### 4.4 Example request structure (NeuralNetwork only)

```json
{
  "input": {
    "train_blob_id": "{{trainBlobId}}",
    "test_blob_id": "{{testBlobId}}",
    "classifier_type": "MLPClassifier",
    "classifier_params": {
      "hidden_layer_sizes": [100],
      "solver": "adam",
      "max_iter": 500,
      "random_state": 42
    },
    "feature_columns": ["magnesium", "hue"],
    "target_column": "target",
    "file_format": "csv"
  },
  "request_timeout_seconds": 300,
  "output": {
    "name": "MLPClassifier training artifacts",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": ["neural-network"],
    "artifact_contract_version": "2.0"
  }
}
```

Illustrative example adapted from the supplied sources; the two feature names are a shortened example, not a fixed feature set. Use actual GUIDs at runtime. The artifact version is from the output contract, not the sample JSON. Do not require train/test IDs, target columns, graph options, evaluation objects, or any other fields in unrelated modules unless their active contracts require them. For example, BernoulliRBM has no target column in the supplied contract.

## 5. Shared output model

Generate `ParallelModel<Module>OutputModel` from the target output contract. The NeuralNetwork reference defines:

| JSON property | C# type | Default / requirement |
|---|---|---|
| `name` | `string` | required, `[Required]` |
| `description` | `string?` | optional |
| `record_type` | `string` | `Generic` |
| `access_tier` | `string` | `Hot` |
| `tags` | `List<string>` | `[]` |
| `artifact_contract_version` | `string` | `2.0` |

Preserve `artifact_contract_version` when present in the active contract even if omitted in examples. Do not assume this version or any default is universal across modules.

## 6. Client generation

Create `public sealed class ParallelModel<Module>Client` with a private readonly `ParallelModelClient _client` and an internal constructor accepting the shared client. Use existing transport methods instead of creating a new `HttpClient`, token provider, serializer or retry implementation.

The following matrix is the NeuralNetwork reference. Rebuild it from each target controller; do not automatically generate unsupported operations.

Base path: `api/v1/ml/model/{modelId:D}/neural-network/job`

| SDK method | HTTP | Path relative to base | Query | Return |
|---|---|---|---|---|
| `SendAsync<TRequest>` | POST | `/send` | none | `Task<JsonElement>` |
| `CancelAsync` | POST | `/{jobId:D}/cancel` | none | `Task<JsonElement>` |
| `StatusAsync` | GET | `/{jobId:D}/status` | none | `Task<JsonElement>` |
| `LogAsync` | GET | `/{jobId:D}/log` | none | `Task<JsonElement>` |
| `ResultAsync` | GET | `/{jobId:D}/result` | `eventType`, `fileName` | `Task<JsonElement>` |
| `ExtractAsync` | POST | `/{jobId:D}/artifact/extract` | `eventType`, `fileName` | `Task<JsonElement>` |
| `DownloadBytesAsync` | GET | `/{jobId:D}/artifact/{blobId:D}/download` | none | `Task<byte[]>` |
| `DownloadToStreamAsync` | GET | same download route | none | `Task` |

The two download methods are SDK conveniences over the same endpoint. Preserve singular `log` vs plural `logs` exactly as declared. Do not substitute `filepath` for `fileName` or vice versa. NeuralNetwork uses `eventType = "neural_network_blob_uploaded"`; result defaults to `result.json`, and the server extraction default is `model.joblib` (the SDK requires the caller to supply the extraction filename).

### 6.1 Method rules

- Send is generic: `where TRequest : class, IParallelModel<Module>SendRequest` and passes the request as `jsonPayload` to `_client.PostAsync`.
- Require `modelId` and, where applicable, `jobId` and `blobId`; reject empty GUIDs. Format route GUIDs with `:D`.
- Include `TimeSpan? timeout = null` and `CancellationToken cancellationToken = default` as the final optional arguments.
- Use `_client.GetAsync`/`PostAsync` with named arguments `endpoint`, `query`, `headers`, `timeout`, `cancellationToken` as appropriate; only supply a body when the API needs one.
- Use `ConfigureAwait(false)` consistently.
- Keep API request timeout (`request_timeout_seconds`) distinct from SDK HTTP timeout (`TimeSpan? timeout`).
- An action parameter not bound by the actual route template is not automatically an SDK route parameter. NeuralNetwork SendAsync has an unused `[FromRoute] blobId`; its route does not include it.

### 6.2 Response handling

All JSON endpoints in the reference return raw `JsonElement`, including log arrays. Do not force them into JSON objects or invent DTOs. Use:

```csharp
private static JsonElement ParseJson(string json)
{
    using JsonDocument document = JsonDocument.Parse(json);
    return document.RootElement.Clone();
}
```

Let the shared transport handle HTTP errors. Preserve response contents, including job IDs, status, topic/subscription, dead-letter details, log timestamps and artifact metadata. Do not catch errors and return empty JSON as success.

## 7. Headers and encryption

Derive encryption header requirements from each endpoint's `[EncryptionKey(...)]` attribute and the controller's `GetEncryptionKey(...)` usage. Derive compute requirements from `[ComputeSize]` and the existing client convention. Authentication and region handling should use the shared client; verify its integration rather than duplicating it.

Reference header names:

```text
X-ParallelModel-Region
X-ParallelModel-Compute-Size
X-ParallelModel-Encryption-Key-Input1
X-ParallelModel-Encryption-Key-Input2
X-ParallelModel-Encryption-Key-Output1
```

| Operation | Encryption headers (NeuralNetwork) | Meaning |
|---|---|---|
| Send | Input1, Input2, Output1 | train, test, job output |
| Cancel / Status / Log | none | no encrypted artifact access |
| Result | Input1 | read job output |
| Extract | Input1, Output1 | read archive, encrypt extracted blob |
| Download | Input1 | decrypt requested blob |

The reference SDK sends compute size for all methods, although the controller explicitly requires `[ComputeSize]` only on Send. Preserve this convention when applicable; do not describe it as a universal server requirement. Other modules may have more/fewer input or output keys. Inspect each controller independently.

- Define header names as private constants; centralize per-module header construction in `CreateHeaders`.
- Validate non-empty compute size and trim it when building the header.
- Validate encryption strings as Base64 decoding to exactly 32 bytes, following the reference. Throw `ParallelModelConfigurationException` for invalid keys or required configuration values.
- Do not put encryption keys in public JSON, logs, sample secrets or exception messages. Never confuse the key used to read a job output archive with the key used to read an extracted blob.

## 8. Artifact downloads

For binary endpoints, use the shared client's `CreateTimeoutToken` and `SendCoreAsync`, `HttpMethod.Get`, and `Accept: */*`. Dispose the response and timeout source. Return bytes using `ReadAsByteArrayAsync`; offer `DownloadToStreamAsync` using `CopyToAsync` for caller-owned writable streams. Do not dispose the caller's destination. Verify the shared transport uses streaming response behavior before claiming that no buffering occurs.

Follow the existing `ParallelModelTransportException` pattern for interrupted HTTP content reads, but use the current module name in the error text. Preserve binary content rather than parsing it as JSON.

## 9. Validation and code style

- Use explicit C# types instead of `var`; use descriptive, unabbreviated local names (e.g. `parallelModelResponse`).
- Preserve established public parameter names for named-argument compatibility when modifying an existing module.
- Preserve `DataAnnotations` and `IValidatableObject` implementations from the public contract. Typical checks include non-empty GUIDs, exact ordinal discriminator matching and non-blank required strings. Do not add arbitrary ranges or rules.
- The reference SendAsync does not explicitly execute recursive DataAnnotations validation. Do not claim client-side validation is executed solely because attributes exist. If adding runtime validation is requested, use the shared project pattern and test nested objects.
- Keep the module self-contained. Do not introduce dependencies or modify server contracts to make SDK generation easier.

## 10. Integration and verification

If root SDK files are supplied, inspect the existing client registration/accessor pattern and add the target module consistently (including any existing ML facade). If not supplied, identify integration as pending; do not invent the root property structure.

Before delivery:

- [ ] Inventory active algorithms in contracts and match them against all job-send examples; report missing or extra examples.
- [ ] Produce exactly one typed request model per active algorithm and a shared marker/output model as applicable.
- [ ] Compare JSON names, types, nesting, defaults, requiredness and validation against the contracts.
- [ ] Serialize representative requests and compare semantic JSON with examples, allowing documented defaults and replacing placeholders with valid GUIDs.
- [ ] Verify every method, route, HTTP verb, query parameter and default against the controller.
- [ ] Verify headers separately for every operation, including key order and meaning.
- [ ] Verify raw JSON arrays/objects and binary download handling.
- [ ] Check for copied module names, routes, events, namespaces and exception messages.
- [ ] Compile against the actual SDK project when available; otherwise report compilation not verified.
- [ ] If tests are available or requested, verify HTTP method/path/query/header/body using a mock transport; exercise send → status → log → result → extract → download for supported operations, and test cancellation separately. Never claim live integration passed without running it.

## 11. Reference audit notes

The supplied NeuralNetwork sources demonstrate three algorithms: `BernoulliRBM`, `MLPClassifier`, and `MLPRegressor`. All three have SDK request models, server request contracts and public JSON examples.

Important observations for future generation:

- The output contract and SDK include `artifact_contract_version = "2.0"`; all three JSON examples omit it. This is an omission of a defaulted field, not a reason to remove it.
- The supervised models use `input.target_column`; BernoulliRBM does not. The internal worker `evaluation = null` is not a public request field in these contracts.
- `DownloadBytesAsync` contains a copied `Model-selection artifact download was interrupted.` message. Use the target module's name instead.
- The reference client has a required extraction `fileName` argument despite the controller's default. This is an SDK API design choice, not an endpoint mismatch.
- Region/authentication implementation, actual serializer options, root SDK registration and full build/test execution cannot be verified from these four supplied files alone.

## 12. Reusable generation instruction

> Generate the `<Module>` ML module for `ParallelModel.Sdk` using this specification and the supplied existing SDK reference, target controller, target request/response contracts and target job-send JSON examples. Preserve the reference SDK's architecture and conventions, derive the target API from active source code, and match the public request schema exactly. Do not infer undocumented parameters, copy server-only properties, generate unsupported endpoints or change unrelated modules. Use explicit types and descriptive variable names. Return the complete generated module in the specified folder structure, preferably as a ZIP, together with a concise source discrepancy and verification report. If the full SDK project is absent, state which integration and build checks remain unverified.

---

Reference inputs: `NeuralNetwork(2).zip`, `NeuralNetworkController(2).cs`, `NeuralNetwork-Contracts.zip`, `v1-job-send.zip`.
