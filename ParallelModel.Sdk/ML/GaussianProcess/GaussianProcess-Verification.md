# GaussianProcess SDK — source and verification notes

Copy `GaussianProcess/` into `ParallelModel.Sdk/ML/`. The module contains five C# files. It follows the supplied Svm SDK transport and the target controller and active request contracts.

## Public API

Base: `api/v1/ml/model/{modelId:D}/gaussian-process/job`

| SDK method | HTTP path relative to base | Encryption headers |
|---|---|---|
| SendAsync | POST /send | Input1 (train), Input2 (test), Output1 (archive) |
| CancelAsync | POST /{jobId}/cancel | None |
| StatusAsync | GET /{jobId}/status | None |
| LogAsync | GET /{jobId}/log | None |
| ResultAsync | GET /{jobId}/result | Input1 (archive) |
| ExtractAsync | POST /{jobId}/artifact/extract | Input1 (archive), Output1 (extracted blob) |
| DownloadBytesAsync / DownloadToStreamAsync | GET /{jobId}/artifact/{blobId}/download | Input1 (extracted blob) |

Result and extract use `eventType = "gaussian_process_blob_uploaded"`; result defaults to `result.json`. The controller defaults extraction to `model.joblib`; the SDK requires the filename explicitly, matching Svm. Compute size is sent on all methods as in Svm; only send explicitly requires it in the controller. Region/authentication are delegated to the shared transport. The unused controller send `blobId` binding is not added to the SDK route.

## Request contracts and examples

Both active algorithms have matching current job-send examples. Classifier parameters are strongly typed (kernel, max_iter_predict, random_state); regressor parameters are strongly typed (kernel, alpha, normalize_y, random_state). Both kernels have name and params.length_scale. Required members, JSON names, nested classes and input validation are retained. The public requests keep target_column and generate_graphs inside input. Server-only keys, compute, resolver attributes and worker payload methods are excluded.

The nested `job-send/v1.zip` contains older examples using input_blob_id and evaluation and omitting generate_graphs; these conflict with the active contracts and outer current examples. The generated SDK follows the active contracts: train_blob_id and test_blob_id, required generate_graphs, no evaluation. Older examples use target_column=label and different feature names; these are sample values, not fixed schema requirements. Both current examples omit artifact_contract_version; the contract's default "2.0" is retained.

## Verification and limitations

- Static checks passed: two algorithm models, public JSON property declarations (types, required modifiers and attributes) against contracts, current example property names (except the defaulted artifact version), route strings and event defaults. Validation logic copied from active contracts. No stale Svm names or routes in the generated client.
- The shared client handles HTTP and JSON parsing follows Svm (including arrays). Binary download methods preserve the caller-owned stream.
- Runtime serialization, recursive DataAnnotations validation, compilation and HTTP integration tests were not executed. The reference client does not invoke recursive request validation. The full SDK project and .NET CLI are absent, so root client registration, region/auth behavior, serializer configuration and streaming behavior of the shared transport remain unverified.
- Register the module in the root client and ML facade using the same existing registration pattern as Svm; those files were not supplied and were not modified.
