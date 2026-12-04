# ParallelModel .NET SDK — Decomposition

## Installation

Copy this `Decomposition` folder into `ParallelModel.Sdk/ML/`. It contains 17 C# files: the module client, marker interface, shared output model and 14 request models. Namespaces are `ParallelModel.Sdk.ML.Decomposition` and `.Models.Requests`. Root client/facade registration is pending because the root SDK files were not provided. Register `ParallelModelDecompositionClient` using the same pattern as `ParallelModelSvmClient` in your actual SDK.

## Supported algorithms

| Algorithm | Required classifier parameters |
|---|---|
| DictionaryLearning | `n_components`, `alpha`, `max_iter` |
| FactorAnalysis | `n_components`, `max_iter` |
| FastICA | `n_components`, `max_iter` |
| IncrementalPCA | `n_components`, `batch_size` |
| KernelPCA | `n_components`, `kernel` |
| LatentDirichletAllocation | `n_components`, `max_iter` |
| MiniBatchDictionaryLearning | `n_components`, `max_iter` |
| MiniBatchNMF | `n_components`, `max_iter` |
| MiniBatchSparsePCA | `n_components`, `max_iter` |
| NMF | `n_components`, `max_iter` |
| PCA | `n_components`, `svd_solver` |
| SparseCoder | `n_components`, `transform_algorithm`, `transform_alpha` |
| SparsePCA | `n_components`, `max_iter` |
| TruncatedSVD | `n_components`, `algorithm` |

Every request has a required `input` and `output`, and `request_timeout_seconds` defaults to 300 (range 1 through `int.MaxValue`). All algorithms require `input_blob_id`, `classifier_type`, typed `classifier_params`, `text_column`, `file_format`, `vectorizer_params` (`ngram_range`, `max_features`, `min_df`), `evaluation` (`test_size`, `random_state`, `shuffle`) and `generate_graphs` inside `input`. The public request is not the worker payload. Output requires `name`, optionally accepts `description`, and defaults `record_type` to `Generic`, `access_tier` to `Hot`, and `tags` to an empty list.

## Client operations

Base: `api/v1/ml/model/{modelId:D}/decomposition/job`.

| Method | HTTP | Relative path | Encryption headers |
|---|---|---|---|
| SendAsync<TRequest> | POST | `/send` | Input1, Output1 |
| CancelAsync | POST | `/{jobId:D}/cancel` | none |
| StatusAsync | GET | `/{jobId:D}/status` | none |
| LogAsync | GET | `/{jobId:D}/log` | none |
| ResultAsync | GET | `/{jobId:D}/result` | Input1 |
| ExtractAsync | POST | `/{jobId:D}/artifact/extract` | Input1, Output1 |
| DownloadBytesAsync | GET | `/{jobId:D}/artifact/{blobId:D}/download` | Input1 |
| DownloadToStreamAsync | GET | same download path | Input1 |

Result and extraction queries use `eventType` and `fileName`. Default event: `decomposition_blob_uploaded`. Result filename defaults to `result.json`. The server extraction filename defaults to `model.joblib`; the SDK explicitly requires `fileName` as in SVM. Compute-size header on all methods follows the SVM SDK convention; only Send declares `[ComputeSize]` on the controller. Keys must be Base64 strings decoding to exactly 32 bytes. For result/extraction, Input1 reads the output archive; for download, Input1 reads the extracted blob. Extraction Output1 is the extracted blob's encryption key. JSON responses return cloned `JsonElement`; downloads return bytes or copy into a caller-owned stream.

## Source differences and decisions

- Decomposition uses one input blob rather than the SVM train/test pair. Send accepts `inputEncryptionKey` and `outputEncryptionKey`, not two input keys.
- Contracts explicitly model algorithm parameters, vectorizer parameters and evaluation. All are preserved; no arbitrary upstream scikit-learn options were added.
- `evaluation` and `generate_graphs` remain nested in public `input`, even though the server moves them to the worker root.
- The Decomposition output contract does not include `artifact_contract_version`; unlike SVM, it is omitted. All 14 examples agree with that public shape.
- The controller declares a Send `blobId` route argument not present in the route template; it is not used in the action body. The SDK does not expose an extra route argument for it.
- DataAnnotations and the nested `IValidatableObject` implementations are preserved; the SDK does not add recursive runtime validation (same as the reference).
- No server services, resolver attributes, worker payload methods, or server-only encryption/compute fields are included.

## Verification

- All 14 active request contracts matched to all 14 job-send JSON examples, with no missing or extra algorithms.
- All 14 examples passed a static recursive check against generated C# JSON property declarations, including requiredness, names, nesting and value types (GUID placeholder treated as a valid sample GUID). The nested declarations and validation bodies were compared directly to the source contracts and are identical. No example/schema discrepancies were found.
- Client routes, HTTP verbs, event/query names, header mappings and key ordering inspected against the supplied controller. Raw JSON and download handling follow the supplied SVM client.
- No .NET compiler/runtime or full SDK project was available. Actual System.Text.Json round-trip execution, SDK compilation, root integration, authentication/region handling, transport buffering behavior, and live/mock endpoint tests remain unverified. The supplied `other/*-response.json` files are empty; response contracts and controller determine the response handling instead.
