# Feature Extraction SDK — source and verification report

## Installation

Copy the `FeatureExtraction/` folder into `ParallelModel.Sdk/ML/`. The supplied reference archive contains only the SVM module, not the root SDK client or ML facade. Register the new `ParallelModelFeatureExtractionClient` using the existing root client/facade convention; no root files were modified.

## Source inventory

- SVM SDK: transport, naming, public method conventions, headers, JSON parsing and binary downloads.
- FeatureExtractionController(1).cs: routes, verbs, query defaults and encryption requirements.
- FeatureExtraction(1).zip: four active request contracts, shared output contract, response contracts.
- feature-extraction(2).zip: four matching public job-send examples.
- ML-SDK-Module-Generation(20261127-102526).md: generation rules.

| Algorithm | Typed classifier parameters | Example |
|---|---|---|
| CountVectorizer | `ngram_range` (List<int>), `min_df` (int), `lowercase` (bool) | matched |
| HashingVectorizer | `n_features` (int), `alternate_sign` (bool), `norm` (string) | matched |
| TfidfTransformer | `norm` (string), `use_idf` (bool), `count_params` (nested model with `ngram_range`) | matched |
| TfidfVectorizer | `ngram_range` (List<int>), `sublinear_tf` (bool), `norm` (string) | matched |

All four require `input_blob_id`, `classifier_type`, `classifier_params`, `text_column`, `file_format`, `evaluation` (test_size, random_state, shuffle) and `generate_graphs` in `input`. The request timeout defaults to 300 seconds. Output requires `name`; description is nullable, record_type defaults to Generic, access_tier to Hot, tags to an empty list.

## HTTP surface

Base: `api/v1/ml/model/{modelId:D}/feature-extraction/job`.

| SDK method | HTTP | Relative path | Encryption headers |
|---|---|---|---|
| SendAsync | POST | /send | Input1, Output1 |
| CancelAsync | POST | /{jobId}/cancel | none |
| StatusAsync | GET | /{jobId}/status | none |
| LogAsync | GET | /{jobId}/log | none |
| ResultAsync | GET | /{jobId}/result | Input1 |
| ExtractAsync | POST | /{jobId}/artifact/extract | Input1, Output1 |
| DownloadBytesAsync | GET | /{jobId}/artifact/{blobId}/download | Input1 |
| DownloadToStreamAsync | GET | same download route | Input1 |

Result and extract query parameters: `eventType` (default `feature_extraction_blob_uploaded`) and `fileName` (result defaults to `result.json`). Controller extract default is `model.joblib`; the SDK requires an explicit filename, following the reference SDK. Compute size is sent for every method as in the SVM reference, although explicitly required by the controller only for send. Result Input1 decrypts the job output; extract Input1 decrypts the job output and Output1 encrypts the extracted artifact; download Input1 decrypts the requested blob.

## Differences and decisions

- No missing or extra job-send examples. No request property discrepancies detected between active contracts and examples.
- Unlike SVM, this module uses one input blob and one input encryption header; no train/test blob pair or Input2 header is added.
- Evaluation and graph settings remain inside public `input`, even though server GetRootFields moves them into the worker root. Server-only compute/encryption properties and worker mapping methods were omitted.
- No `artifact_contract_version` is present in the active output contract or examples, so the SVM output field is not copied.
- The unused controller send route parameter `blobId` is not included in the SDK send method because the route has no such placeholder.
- JSON responses remain raw `JsonElement` (including log arrays); binary responses use the shared transport. No response DTOs or independent HTTP client were generated.
- Data annotations and validation methods are preserved, but SendAsync does not execute recursive DataAnnotations validation, consistent with the reference.

## Verification

- Static comparison of generated public wire property names, C# types and nested class shapes to all four active contracts and the output contract: passed.
- Static comparison of every sample JSON key, nesting and primitive/collection value type with the generated models: passed (blob ID placeholders treated as strings for static matching).
- Static checks for module route segments, event defaults, removal of Input2 and SVM-specific identifiers, and presence of each operation: passed. Controller verbs and encryption attributes were reviewed against the generated methods.
- Actual .NET serialization round-trip, compilation, mock transport and live API tests: not run. The full SDK project, root registration and shared transport implementation are not supplied, and the .NET CLI is unavailable in this environment. Streaming buffering, region/auth behavior and serializer options therefore remain unverified.
