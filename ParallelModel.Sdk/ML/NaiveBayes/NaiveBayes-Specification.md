# ParallelModel .NET SDK — NaiveBayes

## Integration

Copy the `NaiveBayes` folder into `ParallelModel.Sdk/ML/`. The client is `ParallelModel.Sdk.ML.NaiveBayes.ParallelModelNaiveBayesClient`; request models are under `ParallelModel.Sdk.ML.NaiveBayes.Models.Requests`. Register the client using the same root client or ML facade pattern as SVM, passing the shared `ParallelModelClient` to its internal constructor. Root SDK files were not supplied, so registration is not modified or verified.

## Supported algorithms and typed parameters

| Algorithm | Nested classifier parameter model | Required public parameters |
|---|---|---|
| BernoulliNB | BernoulliNBParamsModel | `alpha` (double), `binarize` (double) |
| CategoricalNB | CategoricalNBParamsModel | `alpha` (double) |
| ComplementNB | ComplementNBParamsModel | `alpha` (double), `norm` (bool) |
| GaussianNB | GaussianNBParamsModel | `var_smoothing` (double) |
| MultinomialNB | MultinomialNBParamsModel | `alpha` (double) |

Each request implements `IParallelModelNaiveBayesSendRequest` and preserves its contract's nested input and parameter classes, required properties and `IValidatableObject` checks. `SendAsync` does not explicitly execute recursive DataAnnotations validation, consistent with SVM.

All five inputs require `train_blob_id`, `test_blob_id`, `target_column`, `classifier_type`, `classifier_params`, `feature_columns` and `file_format`. Root `input` and `output` are required; `request_timeout_seconds` defaults to 300 and must be positive. The shared output defaults to `artifact_contract_version = "2.0"`, `record_type = "Generic"`, `access_tier = "Hot"`, and empty `tags`; name is required, description optional.

## HTTP operations

Base: `api/v1/ml/model/{modelId:D}/naive-bayes/job`.

| Method | Verb | Relative route | Encryption header suffixes |
|---|---|---|---|
| SendAsync<TRequest> | POST | `/send` | Input1, Input2, Output1 |
| CancelAsync | POST | `/{jobId:D}/cancel` | none |
| StatusAsync | GET | `/{jobId:D}/status` | none |
| LogAsync | GET | `/{jobId:D}/log` | none |
| ResultAsync | GET | `/{jobId:D}/result` | Input1 |
| ExtractAsync | POST | `/{jobId:D}/artifact/extract` | Input1, Output1 |
| DownloadBytesAsync | GET | `/{jobId:D}/artifact/{blobId:D}/download` | Input1 |
| DownloadToStreamAsync | GET | same as above | Input1 |

Result and extraction use `eventType = "naive_bayes_blob_uploaded"` and `fileName` as query parameters. Result defaults to `result.json`; extraction requires an explicit filename in the SDK (server defaults to `model.joblib`). Send does not take a route blob ID, despite the controller's unused `[FromRoute] blobId` argument.

The client preserves SVM's compute header convention for all methods, while only Send explicitly requires `[ComputeSize]` in the controller. Encryption keys use `X-ParallelModel-Encryption-Key-Input1`, `Input2`, and `Output1` (full common prefix for each), with Base64 validation for 32 decoded bytes. Region/authentication remain the responsibility of the shared transport. JSON responses return cloned `JsonElement` values, including log arrays. Binary download uses shared transport, with both bytes and caller-owned stream methods. No claim is made that the shared transport avoids buffering.

## Source discrepancies and decisions

- The top-level active contracts and five current request JSON files agree on public input and classifier parameter names. The nested `Request/v1.zip` and `job-send/request/v1.zip` contain older single-input (`input_blob_id`) and evaluation schemas. The current controller references separate train/test encryption keys, so the active outer contracts take precedence. The older archive also has a misleading `IsotonicOutputModel.cs` filename that declares `NaiveBayesOutputModel` and lacks the current artifact contract version; it is not included.
- `target_column` is nested in the public input. Internal `GetRootFields()` moves it to the worker root and sets `evaluation = null`. Neither internal method is copied into the SDK. No evaluation field is serialized.
- `generate_graphs` is not an active public field for any of the five algorithms. It is not added merely because the SVM reference has it or the example output description mentions graphs.
- All five current examples omit `artifact_contract_version`; preserve the active default `2.0` nonetheless. Example values are not promoted to defaults for required classifier parameters.
- Current examples differ in train-ID placeholder spelling (`{{trainBlobId}}` vs `{{trainingBlobId}}`); both map to `Guid TrainBlobId`, and neither is a literal SDK value. `CategoricalNB-request-e.json` is the current categorical example.
- No additional upstream scikit-learn parameters or validation rules are introduced. Server-only compute/encryption members and resolver attributes are excluded.

## Verification

- Passed static comparison of every JSON property name, C# type, required modifier, validation attribute and default against the five active contracts and the output contract.
- Passed static comparison of the five current example JSON root/input/parameter/output key sets and classifier parameter value types (allowing the documented omitted output default).
- Retained both root and input validation implementations for each algorithm.
- Checked the seven controller routes and eight SDK operations, result/extraction event defaults, and encryption mappings against the controller; retained the reference transport pattern and explicit C# types.
- No stale SVM routes or names in the generated C# files.
- Actual C# serialization, compilation, mock HTTP tests and live integration were not run: the full SDK project and .NET CLI were not available. Shared transport serializer settings, authentication/region injection and root registration remain unverified.
