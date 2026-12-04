# Linear Model SDK — generation and verification

## Installation

Copy the `LinearModel` folder into `ParallelModel.Sdk/ML/`. The SDK project and root client/facade were not supplied, so register/expose `ParallelModelLinearModelClient` following the existing Svm registration pattern in your project. No unrelated files were modified.

## API surface

Base path: `api/v1/ml/model/{modelId:D}/linear-model/job`.

| Method | Verb | Relative route | Encryption headers |
|---|---|---|---|
| SendAsync | POST | /send | Input1 (train), Input2 (test), Output1 (output) |
| CancelAsync | POST | /{jobId}/cancel | None |
| StatusAsync | GET | /{jobId}/status | None |
| LogAsync | GET | /{jobId}/log | None |
| ResultAsync | GET | /{jobId}/result | Input1 (archive) |
| ExtractAsync | POST | /{jobId}/artifact/extract | Input1 (archive), Output1 (extracted blob) |
| DownloadBytesAsync | GET | /{jobId}/artifact/{blobId}/download | Input1 (requested blob) |
| DownloadToStreamAsync | GET | same download route | Input1 (requested blob) |

JSON endpoints return `JsonElement`; downloads return bytes or write to a caller-owned stream. Result and extract use `eventType` and `fileName` query parameters. Event default: `linear_model_blob_uploaded`. Result filename default: `result.json`. Extraction requires an explicit filename in the SDK (reference convention); server default is `model.joblib`. All methods carry the compute-size header as in Svm; only Send explicitly requires it in the controller. Shared transport is responsible for region/authentication.

## Contract inventory

- `LogisticRegressionCV` — current contract and example matched
- `LogisticRegression` — current contract and example matched
- `PassiveAggressiveClassifier` — current contract and example matched
- `Perceptron` — current contract and example matched
- `RidgeClassifierCV` — current contract and example matched
- `RidgeClassifier` — current contract and example matched
- `SGDClassifier` — current contract and example matched
- `SGDOneClassSVM` — current contract and example matched

All eight algorithms require train/test blob IDs, nonempty feature columns, file format, classifier discriminator, an empty `Dictionary<string, JsonElement>` for classifier parameters, and an explicit `generate_graphs` boolean. Seven require `target_column`; `SGDOneClassSVM` permits null. All permit optional `target_columns`. The timeout defaults to 300 seconds. Output artifact version defaults to `2.0`.

## Source discrepancies and decisions

- Both nested `v1.zip` archives contain older schemas: all eight examples and seven contracts use `input_blob_id` and `evaluation`; the nested LogisticRegressionCV contract already uses train/test IDs but still requires `evaluation`. The top-level contracts/examples use train/test IDs, no public evaluation, and match the current controller's train/test encryption headers. The top-level sources were used for all eight algorithms. No legacy fields were included.
- Current JSON examples omit `output.artifact_contract_version`; the active output contract provides the default `2.0`, retained here.
- Svm uses its own classifier parameter type; Linear Model uses `Dictionary<string, JsonElement>` with an empty-object constraint. Do not supply scikit-learn hyperparameters absent from the active contracts.
- The send action contains an unused `[FromRoute] blobId` not present in its route. It is not a SDK send argument.
- Data annotations and `IValidatableObject` are preserved; Send does not invoke recursive DataAnnotations validation, matching Svm. The server validates requests.
- Internal `GetInput`, `GetRootFields`, resolver attributes, encryption/compute properties are not copied. Public target and graph fields remain under `input`.

## Verification status

- Static audit: eight current contracts and eight current examples matched; no missing or extra algorithms. Public JSON property names, nesting, types/requiredness/defaults and validation retained from contracts. Compared example keys and nullable target behavior; allowed default artifact version omission.
- Client: seven controller routes and eight SDK methods (two download conveniences); route, verbs, event/filename defaults and encryption mapping checked against controller and Svm reference. Module-specific error messages and namespaces checked.
- Runtime serialization, compilation and mock/live HTTP tests not run: complete SDK project and .NET toolchain are unavailable in this environment. Root registration, actual serializer options, shared authentication/region behavior, and transport buffering remain unverified.
