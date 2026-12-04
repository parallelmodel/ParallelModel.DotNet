# Kernel Ridge SDK — source audit

## Sources and scope

Generated from the KernelRidge controller, request/response contracts, public job-send example, SVM SDK reference and ML SDK generation specification. One active algorithm (`KernelRidge`), one matching JSON example. No missing or extra algorithm examples.

Place the `KernelRidge` directory in `ParallelModel.Sdk/ML/`. Root client/facade registration is pending because the root SDK files were not supplied. No unrelated modules were changed.

## Endpoint mapping

Base: `api/v1/ml/model/{modelId:D}/kernel-ridge/job`.

| Method | Verb | Relative route | Encryption headers | Return |
|---|---|---|---|---|
| SendAsync | POST | /send | Input1 (train), Input2 (test), Output1 (job output) | JsonElement |
| CancelAsync | POST | /{jobId:D}/cancel | none | JsonElement |
| StatusAsync | GET | /{jobId:D}/status | none | JsonElement |
| LogAsync | GET | /{jobId:D}/log | none | JsonElement |
| ResultAsync | GET | /{jobId:D}/result | Input1 | JsonElement |
| ExtractAsync | POST | /{jobId:D}/artifact/extract | Input1 (archive), Output1 (extracted blob) | JsonElement |
| DownloadBytesAsync | GET | /{jobId:D}/artifact/{blobId:D}/download | Input1 (requested blob) | byte[] |
| DownloadToStreamAsync | GET | same download route | Input1 (requested blob) | Task |

All methods retain the reference compute-size header convention; only Send has an explicit ComputeSize controller attribute. Authentication and region remain the shared transport's responsibility. Result and Extract query parameters are `eventType` and `fileName`; event default is `kernel_ridge_blob_uploaded`. Result filename defaults to `result.json`. Extract requires the caller to supply a filename (reference SDK convention); controller default is `model.joblib`.

## Request contract and discrepancy notes

- `KernelRidgeJobSendRequestModel` preserves the active contract's required input/output and 300-second request timeout default with range validation.
- `KernelRidgeInputModel` preserves required train/test GUIDs, classifier discriminator, strongly typed `KernelRidgeParamsModel`, feature columns, file format and target column; `IValidatableObject` rules are unchanged.
- Parameters: required `double Alpha`, required `string Kernel`, required `double Gamma`. No defaults inferred from the sample (`1.0`, `rbf`, `0.1`).
- `target_column` remains inside public `input`. Server-only `GetInput`, `GetRootFields`, `evaluation = null`, resolver attributes and ignored encryption/compute properties are not exposed.
- `generate_graphs` is absent from both the active contract and sample; intentionally not copied from SVM. The sample output description mentions graphs but does not establish a public graph toggle.
- `artifact_contract_version` is absent from the example but present in the active output contract with default `2.0`; retained. No other public property mismatch found.
- Controller Send declares a `blobId` route parameter not present in its route template; SDK does not include it.
- Responses preserve raw JSON objects/arrays; no response DTOs are generated. Binary downloads use the reference shared transport pattern, with the caller retaining ownership of destination streams.

## Verification

Completed static checks of contract property names, example shape, algorithm discriminator, output defaults, controller routes/verbs, event defaults and stale SVM identifiers; manually reviewed header mapping and preserved contract validation. DataAnnotations are declared, not recursively executed by SendAsync (same reference behavior). No actual .NET serialization, compilation, mock HTTP or live integration test was run: the full SDK and .NET compiler are absent. Shared serializer, transport behavior, region/auth injection and root registration remain unverified.
