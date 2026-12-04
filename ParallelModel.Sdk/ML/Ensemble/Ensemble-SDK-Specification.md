# ParallelModel .NET SDK — Ensemble

## Sources and structure

Generated from `Ensemble(3).zip` request and response contracts, `EnsembleController.cs`, `Svm(20261126-131318).zip`, `ML-SDK-Module-Generation(9).md`, and `ensemble(4).zip`. Controller governs endpoints, active contracts govern public fields and validation, and the SVM SDK governs client conventions. Copy the `Ensemble/` folder into `ParallelModel.Sdk/ML/`.

- `ParallelModelEnsembleClient.cs`: thin client using shared `ParallelModelClient`.
- `Models/Requests/IParallelModelEnsembleSendRequest.cs`: empty marker interface.
- `Models/Requests/ParallelModelEnsembleOutputModel.cs`: common output configuration.
- `Models/Requests/<Algorithm>JobSendRequestModel.cs`: one model for each of the 18 contracts.

## Algorithms

| Algorithm / exact classifier_type | Target column | Additional input |
|---|---|---|
| AdaBoostClassifier | Required | — |
| AdaBoostRegressor | Required | — |
| BaggingClassifier | Required | — |
| BaggingRegressor | Required | — |
| ExtraTreesClassifier | Required | — |
| ExtraTreesRegressor | Required | — |
| GradientBoostingClassifier | Required | — |
| GradientBoostingRegressor | Required | — |
| HistGradientBoostingClassifier | Required | — |
| HistGradientBoostingRegressor | Required | — |
| IsolationForest | Required | — |
| RandomForestClassifier | Required | Required `sample_weight_column` |
| RandomForestRegressor | Required | — |
| RandomTreesEmbedding | Not defined | — |
| StackingClassifier | Required | — |
| StackingRegressor | Required | — |
| VotingClassifier | Required | — |
| VotingRegressor | Required | — |

Each model has its own strongly typed classifier parameters, including nested estimator settings where defined. Preserve all required members, nullable parameter types and `JsonIgnoreCondition.WhenWritingNull` on optional estimator parameters. No new scikit-learn parameters are introduced.

## Public body

All 18 use `input`, `output`, and `request_timeout_seconds` (default 1800; range 1 to int.MaxValue). All inputs require `train_blob_id`, `test_blob_id`, `file_format`, `data_type`, `feature_columns`, `classifier_type`, `classifier_params`, and `generate_graphs`. Target and sample-weight exceptions are listed above. `feature_columns` has `[Required]` and `[MinLength(1)]`; the original validation logic checks nonempty GUIDs, discriminator, format, feature names and target where applicable. DataAnnotations and `IValidatableObject` are preserved, but the reference client does not explicitly invoke recursive validation.

Output: required `name`, optional `description`, `record_type` defaults to `Generic`, `access_tier` defaults to `Hot`, `tags` defaults to an empty list, `artifact_contract_version` defaults to `2.0`.

Do not include worker-only encryption fields, compute size, resolver attributes, `GetInput()`, `GetRootFields()`, or inactive `evaluation` properties. Target and graph settings remain in the public input.

## Client operations

Base route: `api/v1/ml/model/{modelId:D}/ensemble/job`.

| SDK method | Verb | Relative path | Encryption headers | Return |
|---|---|---|---|---|
| SendAsync<TRequest> | POST | /send | Input1=train, Input2=test, Output1=output | JsonElement |
| CancelAsync | POST | /{jobId}/cancel | None | JsonElement |
| StatusAsync | GET | /{jobId}/status | None | JsonElement |
| LogAsync | GET | /{jobId}/log | None | JsonElement |
| ResultAsync | GET | /{jobId}/result | Input1 | JsonElement |
| ExtractAsync | POST | /{jobId}/artifact/extract | Input1, Output1 | JsonElement |
| DownloadBytesAsync | GET | /{jobId}/artifact/{blobId}/download | Input1 | byte[] |
| DownloadToStreamAsync | GET | /{jobId}/artifact/{blobId}/download | Input1 | Task |

`ResultAsync` and `ExtractAsync` use `eventType=ensemble_blob_uploaded`. Result defaults to `fileName=result.json`; extraction requires a filename in the SDK (the controller defaults to `model.joblib`). The unused send action `blobId` parameter is not in the actual route and is not exposed in the SDK. The `log` path is singular. Compute-size is sent on every operation following the SVM client; only send has the controller's `[ComputeSize]` attribute. Region and authentication remain shared-client responsibilities. Encryption keys are Base64 strings decoding to 32 bytes, transmitted in headers. Downloads use `Accept: */*` and preserve binary data; the destination stream remains caller-owned. Actual shared-client buffering behavior is unverified.

## Source discrepancies

- All 18 direct `job-send/*.json` examples use train/test blob IDs and no evaluation, matching the active request contracts. All 18 duplicate examples in nested `job-send/v1.zip` instead use `input_blob_id` and an `evaluation` object. After replacing those legacy fields, the remaining JSON content matches the direct examples. The SDK follows the active contracts and direct examples, not the nested legacy archive.
- All 18 direct examples omit `output.artifact_contract_version`; the SDK retains the active contract's `2.0` default.
- `RandomForestClassifier.sample_weight_column` is required and present in its example. It is not defined for the regressor. `IsolationForest.target_column` is required by its contract even though it is an anomaly detector; `RandomTreesEmbedding` does not define it.
- The controller uses raw JSON results/log arrays and artifact downloads; no extra typed response DTOs were generated.

## Verification and limitations

- Inventory: 18 active algorithm contracts, 18 generated request models, 18 matching direct examples; no missing or extra direct examples.
- Static recursive check of every direct example against the generated model's JSON property names, nesting, required fields and basic C# types passed after replacing GUID placeholders with valid GUIDs. This was a source-level schema check, not actual .NET serialization.
- Checked controller verbs, routes, query names/defaults, encryption requirements, and SDK client method mapping. Server-only properties and obsolete evaluation models are excluded; optional null-omission attributes retained.
- Full SDK project, root client and ML facade were not supplied. Add the accessor/registration using the existing SDK pattern; no root files were modified. No .NET compiler is available in the working environment, so compilation, actual serialization, mock transport and live integration are not verified.
