# Isotonic SDK module — source audit

Copy the `Isotonic` folder to `ParallelModel.Sdk/ML/`.

## Sources and scope

- `Svm(20261126-123457).zip`: client structure and naming conventions.
- `IsotonicController.cs`: v1 HTTP routes, encryption keys, result and extraction defaults.
- `Isotonic(4).zip`: one active algorithm contract (`IsotonicRegression`), output and response contracts.
- `isotonic(3).zip`: one matching public job-send example.
- `ML-SDK-Module-Generation(7).md`: generation and verification rules.

## Public request

`IsotonicRegressionJobSendRequestModel` contains nested `IsotonicRegressionInputModel` and `IsotonicRegressionClassifierParamsModel`. The parameter model has `bool Increasing` (implicit false default) and required `string OutOfBounds`. The example supplies true and clip; these are not contract defaults. The input requires train/test GUIDs, classifier type, classifier parameters, feature columns, file format and target column. No `generate_graphs` or `evaluation` is present in the public contract or example. The server adds `evaluation = null` internally and moves the target to the worker root; the SDK retains the target in input. Encryption and compute are headers, not body properties. The output includes the contract's default `artifact_contract_version = "2.0"`, omitted by the example. No conflicting public fields or unmatched algorithm examples were found.

## Client

Base path: `api/v1/ml/model/{modelId:D}/isotonic/job`.

| Method | HTTP | Relative path | Encryption headers |
|---|---|---|---|
| SendAsync | POST | /send | Input1 (train), Input2 (test), Output1 |
| CancelAsync | POST | /{jobId}/cancel | None |
| StatusAsync | GET | /{jobId}/status | None |
| LogAsync | GET | /{jobId}/log | None |
| ResultAsync | GET | /{jobId}/result | Input1 |
| ExtractAsync | POST | /{jobId}/artifact/extract | Input1, Output1 |
| DownloadBytesAsync | GET | /{jobId}/artifact/{blobId}/download | Input1 |
| DownloadToStreamAsync | GET | /{jobId}/artifact/{blobId}/download | Input1 |

Result and extraction use `eventType=isotonic_blob_uploaded`; result defaults to `result.json`. Extraction requires explicit `fileName`, as in SVM; the server defaults to `model.joblib`. The SDK retains compute size on all operations for reference compatibility; only send explicitly requires the compute attribute in the controller. Send does not expose the unused controller `blobId` parameter. JSON responses are raw `JsonElement`; download methods preserve bytes. The destination stream is caller-owned.

## Verification and remaining integration

Static checks passed: all public request/output JSON property names, C# types, required modifiers, annotations and declared defaults match the contracts; example keys and discriminator match; route inventory and event defaults match. Manually compared header mappings with the controller. No SVM references or server-only request properties remain. Contract annotations are preserved without adding `IValidatableObject` rules absent from the source. The SVM-style client does not execute recursive DataAnnotations validation itself.

The full SDK, root registration/facade, serializer and transport implementations were not supplied. Register `ParallelModelIsotonicClient` in the existing root SDK pattern if necessary; no root files were invented or changed. Compilation, actual C# serialization, streaming transport behavior, region/auth handling and live or mock integration tests were not verified (no .NET toolchain/full project here). No claim of runtime success is made.
