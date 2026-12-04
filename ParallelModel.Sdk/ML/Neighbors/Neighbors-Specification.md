# Neighbors SDK module — generation and verification

## Installation

Copy the `Neighbors/` folder into `ParallelModel.Sdk/ML/`. The module follows the supplied Svm SDK's layout, client signatures and transport integration. Register `ParallelModelNeighborsClient` in the root SDK using the same existing registration/accessor pattern as `ParallelModelSvmClient`. Root SDK files were not supplied, so no root registration was fabricated or modified.

## Algorithms and request schemas

All 10 active request contracts have exactly one corresponding JSON example and generated request model. All require `input.train_blob_id`, `input.test_blob_id`, `input.classifier_type`, `input.classifier_params`, `input.feature_columns`, `input.file_format` and `input.generate_graphs`. `input.target_column` is required only as shown below. The discriminator is required and validated ordinally. Request timeout defaults to 300 seconds.

| Algorithm | Target required | Classifier parameters (C# types) |
|---|---|---|
| KNeighborsClassifier | Yes | `n_neighbors` (int), `weights` (string) |
| KNeighborsRegressor | Yes | `n_neighbors` (int), `weights` (string) |
| KNeighborsTransformer | No | `n_neighbors` (int), `mode` (string) |
| KernelDensity | No | `bandwidth` (double) |
| LocalOutlierFactor | No | `n_neighbors` (int), `novelty` (bool) |
| NearestCentroid | Yes | `{}` (empty typed class) |
| NeighborhoodComponentsAnalysis | Yes | `n_components` (int), `max_iter` (int), `random_state` (int) |
| RadiusNeighborsClassifier | Yes | `radius` (double), `outlier_label` (string) |
| RadiusNeighborsRegressor | Yes | `radius` (double) |
| RadiusNeighborsTransformer | No | `radius` (double), `mode` (string) |

The nested parameter classes are strongly typed according to the target contracts (not copied from SVM's `JsonElement` approach). `NearestCentroidParamsModel` is intentionally empty and represents `{}`. Encryption keys and compute size are headers, not JSON. No evaluation properties are generated; the commented-out evaluation classes and server-only `GetInput()` and `GetRootFields()` are omitted. All active input validation logic and property attributes are retained; as in SVM, `SendAsync` does not itself execute recursive DataAnnotations validation.

## HTTP API

Base: `api/v1/ml/model/{modelId:D}/neighbors/job`

| SDK method | Verb | Relative path | Encryption headers | Return |
|---|---|---|---|---|
| SendAsync | POST | /send | Input1 (train), Input2 (test), Output1 (archive) | JsonElement |
| CancelAsync | POST | /{jobId}/cancel | None | JsonElement |
| StatusAsync | GET | /{jobId}/status | None | JsonElement |
| LogAsync | GET | /{jobId}/log | None | JsonElement |
| ResultAsync | GET | /{jobId}/result | Input1 (archive) | JsonElement |
| ExtractAsync | POST | /{jobId}/artifact/extract | Input1 (archive), Output1 (extracted blob) | JsonElement |
| DownloadBytesAsync | GET | /{jobId}/artifact/{blobId}/download | Input1 (extracted blob) | byte[] |
| DownloadToStreamAsync | GET | /{jobId}/artifact/{blobId}/download | Input1 (extracted blob) | Task |

Encryption header prefix: `X-ParallelModel-Encryption-Key-`. Compute size is sent on every operation to match the reference SDK; the controller explicitly annotates only send with `[ComputeSize]`. The shared client remains responsible for authentication, region and HTTP errors. JSON responses remain raw `JsonElement` (including log arrays). The download methods use the shared transport; actual buffering behavior depends on it.

Result and extract query names: `eventType`, `fileName`. Both use `neighbors_blob_uploaded` by default. Result defaults to `result.json`; extraction requires an explicit filename in the SDK, preserving the SVM method signature, although the server defaults to `model.joblib`. Use the archive encryption key when retrieving results or extracting; use the extracted blob encryption key when downloading that blob.

## Source discrepancies and decisions

- All 10 examples match active input and parameter property names and example parameter types; no missing/extra algorithms or public input properties were found.
- All examples omit `output.artifact_contract_version`. The output contract defines it as `2.0`; the SDK preserves that default.
- Send action declares a `[FromRoute] Guid blobId`, but neither the base route nor send action template binds it. The SDK does not add an extra blob ID to the route.
- The reference SVM uses raw JSON parameters for its own algorithms, while the Neighbors contracts define explicit parameter classes. The Neighbors models retain those types.
- Server-side response DTOs and resolver/service logic are intentionally not copied into the SDK.

## Verification status

- Passed static inventory, active property/type/requiredness comparison, nested validation body comparison, example field and parameter-value type checks, output default checks, controller route and event default checks, and source scan for old module names and server-only fields.
- The client is adapted directly from the supplied SVM transport implementation; key mapping, HTTP methods and query names were reviewed against the controller.
- Not executed: actual C# serialization round trips, compilation, mock HTTP tests, or live integration tests. The full SDK project and .NET compiler/runtime were not supplied/available. Root client registration, actual serializer configuration, authentication/region injection, and streaming transport behavior remain unverified.
