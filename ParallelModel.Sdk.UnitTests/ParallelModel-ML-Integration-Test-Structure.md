# ParallelModel .NET SDK — Generalised ML Integration Test Structure

## 1. Purpose and scope

Use this specification to generate or update live xUnit integration tests for ML modules in `ParallelModel.Sdk.UnitTests`, using `ML.Svm.cs` as the reference implementation.

This pattern is primarily for modules that consume cached **train and test datasets from feature selection** and execute a single job using both partitions. It can be adapted for earlier pipeline stages or modules with different input contracts.

Examples of potential target modules: `NeuralNetwork`, `LinearModel`, `Neighbors`, `NaiveBayes`, `Tree`, `Ensemble`, `GaussianProcess`, `KernelRidge`, `Isotonic`.

The examples containing `Module`, `Algorithm` or `<Module>` are templates, not existing SDK types. Resolve them against the actual module implementation before generating code.

## 2. Required source files

Inspect the following before generating a test:

| Source | Extract or verify |
|---|---|
| Reference integration test (`ML.Svm.cs`) | Test class structure, data enumeration, job lifecycle, cache and logging pattern |
| Target module SDK client | Exact method signatures for send, status, logs, result, extraction and download |
| Target module request models and interfaces | Supported algorithms, input/output types, required and optional properties |
| Controller and job contracts, if available | Endpoint semantics, supported requests, validation and encryption requirements |
| Job-send JSON examples, if available | Exact algorithm identifiers and valid parameter values |
| `TestCacheHelper` | Existing upstream cache record types, load functions and upsert behaviour |
| `TestInputMetadataHelper` | CSV metadata extraction and feature/target handling |
| `TestJobHelper` | Throttling, job completion, validation and artifact handling |
| `TestResponseWriterHelper` | Module output paths, `ScopedRunLog`, filenames and error recording |
| `TestEnvironmentHelper` | Environment loading and required configuration |

Do not invent endpoints, request properties, algorithm identifiers, cache fields or helper signatures. Do not modify shared helpers unless necessary and explicitly requested.

## 3. Pipeline and execution model

```text
Dataset
  → ModelSelection (TrainTestSplit)
  → Impute
  → Preprocessing
  → FeatureSelection
  → ML module
       → Send
       → Status
       → Logs
       → Result
       → Extract
       → Download
       → Cache extracted artifact IDs
```

The reference test reads the **immediately preceding feature-selection cache**, rather than re-running upstream jobs or resolving every earlier cache.

For each distinct upstream configuration, enumerate all compatible algorithms of the target module. Each `(dataset, modelselection, impute, preprocessing, featureselection, algorithm)` combination is a separate xUnit theory case.

For modules that accept both `TrainBlobId` and `TestBlobId`, submit one job for the pair. Do not submit independent training jobs for the train and test partitions. For earlier modules or single-input algorithms, use the actual module contract rather than forcing this two-input design.

## 4. File and class naming

```text
ParallelModel.Sdk.UnitTests/
├── ML.<Module>.cs
├── Helpers/
│   ├── TestCacheHelper.cs
│   ├── TestEnvironmentHelper.cs
│   ├── TestInputMetadataHelper.cs
│   ├── TestJobHelper.cs
│   └── TestResponseWriterHelper.cs
└── output/
    └── cache/
        └── ml.<module>.json
```

Helper filenames above reflect the helper class names; verify actual paths in the repository.

Use:

- File: `ML.<Module>.cs`
- Namespace: `ParallelModel.Sdk.UnitTests`
- Class: `public sealed class <Module>`
- Collection: `[Collection("<Module>Integration")]`
- Theory data property: `<Module>Requests`
- Single integration test method: `Run`
- Cache record: `<Module>CacheEntry`
- Cache comparison: `SameCacheEntry`
- Cache filename: `ml.<module>.json`, using the established repository naming convention.
- SDK client property: the actual module client on `ParallelModelClient`.

Use explicit C# types for variables; avoid `var` and abbreviated variable names. Use meaningful full names, such as `parallelModelClient`, `featureSelectionAttribute`, and `parallelModelModuleOutputModel`.

## 5. Required imports

Replace the module-specific request namespace with the real namespace.

```csharp
using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.ML.Module.Models.Requests;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Reflection;
using System.Text.Json;
using static ParallelModel.Sdk.UnitTests.Helpers.TestCacheHelper;
using static ParallelModel.Sdk.UnitTests.Helpers.TestInputMetadataHelper;
using static ParallelModel.Sdk.UnitTests.Helpers.TestJobHelper;
using static ParallelModel.Sdk.UnitTests.Helpers.TestResponseWriterHelper;
```

Add other imports only when required by the actual request models.

## 6. Upstream configuration attribute

For a training module that consumes feature-selection results, declare a nested attribute:

```csharp
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class FeatureSelectionAttribute(
    string dataset,
    string modelselection,
    string impute,
    string preprocessing,
    string featureselection) : Attribute
{
    public string Dataset { get; } = dataset;
    public string ModelSelection { get; } = modelselection;
    public string Impute { get; } = impute;
    public string Preprocessing { get; } = preprocessing;
    public string FeatureSelection { get; } = featureselection;
}
```

For other pipeline stages, adapt the attribute to the immediately preceding stage and include only the relevant upstream configuration fields.

## 7. Theory data generation

Use reflection to read configuration attributes from `Run`. Deduplicate the complete upstream configuration, then expand it into compatible algorithm cases.

```csharp
public static TheoryData<string, string, string, string, string, string> ModuleRequests
{
    get
    {
        TheoryData<string, string, string, string, string, string> moduleRequests = new();

        foreach (FeatureSelectionAttribute featureSelectionAttribute in typeof(Module)
            .GetMethod(nameof(Run))!
            .GetCustomAttributes<FeatureSelectionAttribute>()
            .DistinctBy(attribute => (
                attribute.Dataset,
                attribute.ModelSelection,
                attribute.Impute,
                attribute.Preprocessing,
                attribute.FeatureSelection)))
        {
            foreach (string moduleAlgorithm in AlgorithmsFor(featureSelectionAttribute.Dataset))
            {
                moduleRequests.Add(
                    featureSelectionAttribute.Dataset,
                    featureSelectionAttribute.ModelSelection,
                    featureSelectionAttribute.Impute,
                    featureSelectionAttribute.Preprocessing,
                    featureSelectionAttribute.FeatureSelection,
                    moduleAlgorithm);
            }
        }

        return moduleRequests;
    }
}
```

The generic type arguments in `TheoryData` must match the parameter count and types in `Run`.

### Algorithm compatibility

Implement a dataset-to-algorithm mapping through:

```csharp
private static string[] AlgorithmsFor(string dataset) => dataset switch
{
    "LoadDiabetes" => /* verified regression-compatible algorithm names */,
    "LoadBreastCancer" => /* verified classification-compatible algorithm names */,
    _ => throw new NotSupportedException(
        $"No module task mapping for '{dataset}'.")
};
```

The above is pseudocode: replace both comments with actual string arrays.

The SVM reference uses:

| Dataset | Algorithms |
|---|---|
| LoadDiabetes | `LinearSVR`, `NuSVR`, `SVR`, `OneClassSVM` |
| LoadBreastCancer | `l1_min_c`, `LinearSVC`, `NuSVC`, `SVC`, `OneClassSVM` |

Do not copy SVM algorithm names into other modules. Map supervised regression, classification and unsupervised algorithms according to the target module and input requirements. Do not assume every algorithm accepts every dataset or default parameters.

## 8. Cache model and identity

The reference caches extracted artifacts with their upstream lineage.

```csharp
internal sealed record ModuleCacheEntry(
    string Dataset,
    string Modelselection,
    string Impute,
    string Preprocessing,
    string Featureextrac,
    string Modulealgo,
    string Partition,
    Guid BlobId,
    string ArtifactPath,
    Guid InputBlobId,
    Guid FeatureSelectionBlobId,
    Guid PreprocessingBlobId,
    Guid? ImputedBlobId,
    Guid TrainBlobId,
    Guid TestBlobId,
    Guid JobId);
```

`Featureextrac` and `Svmalgo` are the actual names in the reference SVM record; `Modulealgo` is a placeholder for the target module field. Retain the existing serialized property names where downstream tests rely on them. Do not rename existing cache keys silently.

| Field | Meaning in the reference |
|---|---|
| Dataset, Modelselection, Impute, Preprocessing, Featureextrac | Upstream configuration identity |
| Modulealgo | Current algorithm |
| Partition | `train` or `test` lineage |
| BlobId | Blob ID returned after extracting the current output artifact |
| ArtifactPath | Path inside the job output archive |
| InputBlobId | Feature-selection output blob used as input for this partition |
| FeatureSelectionBlobId | Same immediate upstream blob ID |
| PreprocessingBlobId | Upstream feature-selection cache entry's `InputBlobId` |
| ImputedBlobId | `null`; earlier imputation lineage is not loaded by the reference test |
| TrainBlobId, TestBlobId | Both input blob IDs used for the combined job |
| JobId | Job that produced the output artifact |

Use the complete logical key for upserting an entry:

```csharp
private static bool SameCacheEntry(
    ModuleCacheEntry entry,
    ModuleCacheEntry newEntry) =>
    Same(entry.Dataset, newEntry.Dataset) &&
    Same(entry.Modelselection, newEntry.Modelselection) &&
    Same(entry.Impute, newEntry.Impute) &&
    Same(entry.Preprocessing, newEntry.Preprocessing) &&
    Same(entry.Featureextrac, newEntry.Featureextrac) &&
    Same(entry.Modulealgo, newEntry.Modulealgo) &&
    Same(entry.Partition, newEntry.Partition) &&
    Same(entry.ArtifactPath, newEntry.ArtifactPath);
```

Do not use blob or job IDs as the logical deduplication key; a rerun can produce new IDs for the same configuration and artifact. Use the existing `Same` and `UpsertAsync` helpers.

## 9. Main test declaration

```csharp
[Theory]
[MemberData(nameof(ModuleRequests))]
[Trait("Category", "Integration")]
[FeatureSelection(
    dataset: "LoadDiabetes",
    modelselection: "TrainTestSplit",
    impute: "SimpleImputer",
    preprocessing: "StandardScaler",
    featureselection: "RFE")]
[FeatureSelection(
    dataset: "LoadBreastCancer",
    modelselection: "TrainTestSplit",
    impute: "SimpleImputer",
    preprocessing: "StandardScaler",
    featureselection: "RFE")]
public async Task Run(
    string dataset,
    string modelselection,
    string impute,
    string preprocessing,
    string featureselection,
    string moduleAlgorithm)
{
    // Implement the following sections inside this method.
}
```

Keep one `Run` method rather than a separate integration test for every algorithm. Reuse existing helpers instead of duplicating job handling or response-writing code.

## 10. Load environment, input cache and scoped log

At the start of `Run`:

```csharp
TestEnvironmentHelper.LoadEnvIfAvailable();
CancellationToken cancellationToken = TestContext.Current.CancellationToken;

string cacheDirectory = Path.Combine(
    TestResponseWriterHelper.GetOutputRoot(), "cache");

(FeatureSelectionCacheEntry trainCacheEntry,
    FeatureSelectionCacheEntry testCacheEntry) =
    await TestCacheHelper.LoadFeatureSelectionAsync(
        cacheDirectory,
        dataset,
        modelselection,
        impute,
        preprocessing,
        featureselection,
        cancellationToken);

ScopedRunLog runLog = new(
    TestResponseWriterHelper.Module,
    $"{dataset}-{modelselection}-{impute}-{preprocessing}-{featureselection}",
    moduleAlgorithm,
    cancellationToken);

Func<string, object, Task> SaveAsync = runLog.SaveAsync;
```

Replace `TestResponseWriterHelper.Module` with the existing module-specific output identifier. If the identifier does not exist, identify the necessary helper change separately.

The remainder of the job execution is placed inside a `try` block. Record the exact upstream cache entries:

```csharp
Guid? trainImputedBlobId = null;
Guid? testImputedBlobId = null;

await SaveAsync("input-cache", new
{
    train = trainCacheEntry,
    test = testCacheEntry
});
```

Do not invent earlier lineage when it is unavailable.

## 11. Create the authenticated SDK client

```csharp
Guid modelId = TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
string computeSize = TestEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
string encryptionKey = TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");

ParallelModelClient parallelModelClient = new(
    new DefaultParallelModelAuthenticationOptions
    {
        Region = TestEnvironmentHelper.Required("PARALLELMODEL_REGION"),
        ClientId = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
        ClientSecret = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
        Timeout = ApiTimeout,
        AutoRefreshToken = true,
        RefreshBeforeExpiry = TimeSpan.FromMinutes(2),
        RetryOnUnauthorized = true,
        MaxRetries = 3
    });
```

The reference passes the same configured encryption key for its input/output key arguments. Use the actual target client's encryption requirements; do not assume all modules have three key arguments. Never hardcode or record credentials or encryption keys in test logs.

## 12. Resolve input metadata from actual CSV files

```csharp
Guid trainBlobId = trainCacheEntry.BlobId;
Guid testBlobId = testCacheEntry.BlobId;

InputMetadata inputMetadata = await ReadCsvMetadataAsync(
    parallelModelClient,
    modelId,
    trainBlobId,
    testBlobId,
    encryptionKey,
    cancellationToken);

string[] featureColumns = inputMetadata.FeatureColumns;
string trainTarget = inputMetadata.TargetColumn ?? "target";

await SaveAsync("training-input", new
{
    trainBlobId,
    testBlobId,
    featureColumns,
    targetColumn = trainTarget
});
```

Adjust the logged target to match the actual submitted request for the algorithm (e.g., `null` for an unsupervised algorithm that does not consume labels).

The SVM reference delegates metadata discovery to `ReadCsvMetadataAsync` and falls back to `"target"` if a target is not detected, leaving validation to the worker. The helper source is not supplied, so its exact column matching or exclusion logic is not established by this file.

### Recommended data correctness checks (not implemented directly in the reference)

- Use the same feature names and ordering for both partitions.
- Exclude target and metadata columns from the feature list.
- Fit feature selection on training data and apply the same fitted selection to test data. Intersecting independently selected feature sets does not correct leakage.
- Preserve the target through upstream transformations for supervised jobs. A fallback name does not restore a missing target column.
- Confirm compatible feature types and shapes, and enforce nonempty feature lists where required.
- For unsupervised algorithms, omit or null the target only as allowed by the actual contract.

Do not introduce these checks as silent changes to shared helpers when asked only to replicate the test structure.

## 13. Construct the output model

```csharp
ParallelModelModuleOutputModel parallelModelModuleOutputModel = new()
{
    Name = $"{dataset}-{modelselection}-{impute}-{preprocessing}-{featureselection}-{moduleAlgorithm}.zip",
    Description = "Module integration test using cached feature selection outputs",
    RecordType = "Generic",
    AccessTier = "Hot",
    Tags = ["module", dataset, featureselection, moduleAlgorithm]
};
```

Use the actual module output type and supported metadata fields. Keep deterministic output names identifying all upstream stages and the current algorithm.

## 14. Typed send helper (local function)

Use a local generic function inside `Run`, not a new shared helper class:

```csharp
async Task<JsonElement> SendTypedAsync<TRequest>(
    TRequest moduleJobSendRequestModel)
    where TRequest : class, IParallelModelModuleSendRequest
{
    await SaveAsync("send-request", moduleJobSendRequestModel);
    await WaitToSendAsync(cancellationToken);

    return await parallelModelClient.ModuleClient.SendAsync(
        modelId,
        moduleJobSendRequestModel,
        computeSize,
        encryptionKey,
        encryptionKey,
        encryptionKey,
        ApiTimeout,
        cancellationToken);
}
```

Use the actual send-request interface and client signature. Preserve the shared send throttle and cancellation token; do not implement independent sleep loops.

## 15. Algorithm-specific request construction

Use a switch expression and the actual typed SDK request model for every supported algorithm.

```csharp
JsonElement sendResponse = moduleAlgorithm switch
{
    "Algorithm" => await SendTypedAsync(
        new AlgorithmJobSendRequestModel
        {
            Input = new AlgorithmJobSendRequestModel.AlgorithmInputModel
            {
                TrainBlobId = trainBlobId,
                TestBlobId = testBlobId,
                ClassifierType = "Algorithm",
                ClassifierParams = JsonSerializer.SerializeToElement(new { }),
                FeatureColumns = featureColumns.ToList(),
                FileFormat = "csv",
                TargetColumn = trainTarget,
                GenerateGraphs = true
            },
            Output = parallelModelModuleOutputModel,
            RequestTimeoutSeconds = 300
        }),

    // Add one branch per verified algorithm.

    _ => throw new NotSupportedException(moduleAlgorithm)
};
```

This is the SVM-shaped pattern, not a universal request contract.

Rules:

- Match the algorithm identifier exactly, including case and underscores.
- Use typed parameter models instead of `JsonElement` if the SDK defines them.
- Do not add `Evaluation` or `InputBlobId` to a request that does not define them.
- Do not replace a single-input contract with train/test IDs.
- Use actual metadata-driven features instead of hardcoded dataset columns.
- Use valid algorithm-specific parameters when defaults are not sufficient.
- `GenerateGraphs = true` and `RequestTimeoutSeconds = 300` are the reference defaults; use them only if supported.
- For algorithms that do not require a target, follow the actual request model and worker contract. In SVM, `OneClassSVM` uses `TargetColumn = null`.
- Do not include unrelated parameters from a different module or infer undocumented properties.

## 16. Complete the job through shared lifecycle helper

Delegate job completion to `TestJobHelper.CompleteAsync`. Supply module client calls rather than duplicating polling, log retrieval or artifact extraction logic.

```csharp
await CompleteAsync(
    sendResponse,
    moduleAlgorithm,
    ["model.joblib", "result.json"],

    jobId => parallelModelClient.ModuleClient.StatusAsync(
        modelId, jobId, computeSize, ApiTimeout, cancellationToken),

    jobId => parallelModelClient.ModuleClient.LogAsync(
        modelId, jobId, computeSize, TimeSpan.FromSeconds(30), cancellationToken),

    jobId => parallelModelClient.ModuleClient.ResultAsync(
        modelId, jobId, computeSize, encryptionKey,
        timeout: ApiTimeout, cancellationToken: cancellationToken),

    (jobId, artifactPath) => parallelModelClient.ModuleClient.ExtractAsync(
        modelId, jobId, artifactPath, computeSize, encryptionKey, encryptionKey,
        timeout: ApiTimeout, cancellationToken: cancellationToken),

    (jobId, blobId) => parallelModelClient.ModuleClient.DownloadBytesAsync(
        modelId, jobId, blobId, computeSize, encryptionKey,
        ApiTimeout, cancellationToken),

    async (jobId, blobId, artifactPath) =>
    {
        // Upsert extracted artifact metadata here (see Section 17).
    },

    runLog,
    cancellationToken);
```

Expected lifecycle:

| Operation | Responsibility |
|---|---|
| Send | Submit the typed request and obtain the job response |
| Status | Track execution to a terminal state |
| Logs | Retrieve job logs |
| Result | Obtain job output and artifact information |
| Extract | Obtain an uploaded blob ID for an artifact |
| Download | Retrieve artifact bytes |
| Cache callback | Upsert extracted artifact IDs and lineage |

The precise polling intervals, retry rules, response validation, extraction order and download/cache callback order are implemented in `CompleteAsync`, whose source was not supplied. Reuse and inspect that helper rather than asserting its unverified internals.

### Required artifacts

Configure the required artifact list per algorithm and contract.

Reference SVM behaviour:

```csharp
svmAlgorithm == "l1_min_c"
    ? ["result.json"]
    : ["model.joblib", "result.json"]
```

Do not universally require a model file for algorithms that produce only statistics, scores or other results. Other artifacts such as predictions, plots and metrics should be handled according to the module's actual result and helper behaviour.

## 17. Save artifact cache entries

In the `CompleteAsync` callback:

```csharp
async (jobId, blobId, artifactPath) =>
{
    ModuleCacheEntry trainOutputCacheEntry = new(
        dataset, modelselection, impute, preprocessing,
        featureselection, moduleAlgorithm, "train",
        blobId, artifactPath, trainBlobId,
        trainCacheEntry.BlobId,
        trainCacheEntry.InputBlobId,
        trainImputedBlobId,
        trainBlobId, testBlobId, jobId);

    ModuleCacheEntry testOutputCacheEntry = new(
        dataset, modelselection, impute, preprocessing,
        featureselection, moduleAlgorithm, "test",
        blobId, artifactPath, testBlobId,
        testCacheEntry.BlobId,
        testCacheEntry.InputBlobId,
        testImputedBlobId,
        trainBlobId, testBlobId, jobId);

    await UpsertAsync(
        cacheDirectory,
        "ml.module.json",
        new ModuleCacheEntry[]
        {
            trainOutputCacheEntry,
            testOutputCacheEntry
        },
        SameCacheEntry,
        cancellationToken);
}
```

This matches the reference's two lineage records for each extracted artifact: both records use the same output `blobId` and `jobId`, because one combined train/test job produced the artifact. It does **not** mean that separate train and test output files exist.

Example logical cache entry (illustrative IDs and lower-case JSON keys; verify the serializer's real naming policy):

```json
[
  {
    "dataset": "LoadDiabetes",
    "modelselection": "TrainTestSplit",
    "impute": "SimpleImputer",
    "preprocessing": "StandardScaler",
    "featureextrac": "RFE",
    "modulealgo": "Algorithm",
    "partition": "train",
    "blobId": "<extracted-artifact-blob-id>",
    "artifactPath": "model.joblib",
    "inputBlobId": "<train-feature-selection-blob-id>",
    "featureSelectionBlobId": "<train-feature-selection-blob-id>",
    "preprocessingBlobId": "<train-preprocessing-blob-id>",
    "imputedBlobId": null,
    "trainBlobId": "<train-feature-selection-blob-id>",
    "testBlobId": "<test-feature-selection-blob-id>",
    "jobId": "<job-id>"
  }
]
```

The reference upserts within the artifact callback, not in a final bulk write after all theory cases. Preserve the shared helper's cache concurrency and serialization behaviour. For jobs with genuinely separate partition artifacts, adapt the lineage mapping to the actual output rather than duplicating both entries blindly.

## 18. Output and response directory convention

The `ScopedRunLog` receives the module identifier, complete upstream configuration, and current algorithm. The intended logical organisation is:

```text
output/
├── <module>/
│   └── LoadDiabetes-TrainTestSplit-SimpleImputer-StandardScaler-RFE/
│       └── <Algorithm>/
│           ├── *input-cache*.json
│           ├── *training-input*.json
│           ├── *send-request*.json
│           ├── *send-response*.json
│           ├── *status*.json
│           ├── *logs*.json
│           ├── *result*.json
│           ├── *extract*.json
│           └── artifacts/
│               ├── model.joblib
│               ├── result.json
│               └── <other actual output artifacts>
└── cache/
    └── ml.<module>.json
```

This tree is a proposed representation of the logging scope; exact prefixes, sequence numbers, response files and artifact paths depend on `TestResponseWriterHelper` and `CompleteAsync`. Only `input-cache`, `training-input` and `send-request` labels are explicitly saved by the supplied test. Keep actual response files and artifacts in the algorithm's scoped directory according to the existing writer, not an invented second logging system.

## 19. Error handling and cancellation

Wrap execution after cache loading and scoped log construction as in the reference:

```csharp
try
{
    // Save cache input.
    // Initialise client.
    // Resolve metadata.
    // Construct and send typed request.
    // Complete job and persist cache.
}
catch (Exception exception) when (exception is not OperationCanceledException)
{
    await runLog.ErrorAsync(exception);
    throw;
}
```

Do not swallow job failures or convert them into successful tests. Pass the xUnit cancellation token to all applicable async calls. The reference does not catch failures that occur before entering its `try` block (e.g. cache loading), and does not implement a separate cancellation endpoint test.

## 20. Adapting the pattern to different pipeline stages

The following are proposed adaptations, not additional behaviours observed in `ML.Svm(2).cs`.

| Current stage | Upstream data | Typical configuration fields |
|---|---|---|
| Dataset | No upstream cache required | Dataset algorithm |
| ModelSelection | Dataset | Dataset, model-selection algorithm |
| Impute | ModelSelection | Dataset, modelselection, impute algorithm |
| Preprocessing | Impute | Dataset, modelselection, impute, preprocessing algorithm |
| FeatureSelection | Preprocessing | Dataset, modelselection, impute, preprocessing, feature-selection algorithm |
| Training / estimator | FeatureSelection | Dataset, modelselection, impute, preprocessing, featureselection, module algorithm |
| Prediction / evaluation | Relevant model and evaluation data | Model and data lineage, algorithm-specific settings |

Choose the correct cache loader, attribute, theory arity, output model, input IDs, partition handling and cache record for each stage. In particular, transformation stages must preserve the fit/transform relationship between train and test for valid ML evaluation. Do not require feature-selection data for every ML module if its actual upstream contract differs.

## 21. Test generation checklist

- [ ] Identify all supported algorithms from the real module's request models and contracts.
- [ ] Create `ML.<Module>.cs` using the module's real namespace and SDK client.
- [ ] Keep one `Run` theory with configuration attributes and deduplicated algorithm expansion.
- [ ] Map algorithms to compatible datasets.
- [ ] Load only the required upstream cache; do not rerun earlier jobs.
- [ ] Use explicit types, full variable names and existing helpers.
- [ ] Use actual blob IDs and metadata-derived features.
- [ ] Respect supervised/unsupervised target handling and actual request schemas.
- [ ] Log upstream inputs and typed send requests.
- [ ] Use `WaitToSendAsync` and `CompleteAsync`.
- [ ] Configure required artifacts per algorithm.
- [ ] Upsert artifact IDs and correct lineage using the complete logical cache identity.
- [ ] Preserve the established output directory convention and serialized cache field names.
- [ ] Propagate cancellation and rethrow non-cancellation failures.
- [ ] Verify compilation against actual SDK and helper signatures.
- [ ] Execute selected live cases before claiming the full integration suite passes.

## 22. Reusable instruction for generating a new ML test

Use the following instruction with this document and the target module source files:

> Generate `ML.<Module>.cs` in `ParallelModel.Sdk.UnitTests`, following the generalised integration test structure derived from `ML.Svm(2).cs`. Inspect the target module's SDK client, typed request models, interfaces, controller, job contracts and example job-send JSONs where available. Generate one `Run` theory with upstream configuration attributes, deduplicated theory data and dataset-compatible algorithm mapping. Load the immediately preceding cache using the existing helpers, resolve input metadata, build typed algorithm requests, submit jobs through `WaitToSendAsync`, and complete them through `CompleteAsync`. Save scoped responses and artifacts through existing logging helpers. Upsert each extracted artifact into `ml.<module>.json` with the correct configuration identity, partition and blob lineage. Use explicit C# variable types and meaningful full variable names. Do not invent unsupported properties, methods, parameters or algorithms. Do not duplicate shared helper implementations or modify unrelated files. Adapt the pattern to the real module contract, and report any missing types, helpers or unverifiable assumptions.

## 23. Source and limitations

Reference: `ML.Svm(2).cs` (303 physical lines; supplied SVM integration test).

- Lines 13–72: collection, attribute, theory data, algorithm mapping and cache identity.
- Lines 74–135: environment, input cache, authentication, CSV metadata and output model.
- Lines 137–276: local typed send function and algorithm switch.
- Lines 278–300: shared completion lifecycle, artifact cache callback and exception handling.

Only the SVM test was provided. The target SDK modules, helper implementations, actual output folders, serializers and worker contracts were not inspected. The module-neutral C# examples are scaffolding; they are not a compiled test or confirmation of live execution. Verify all placeholder types and method signatures against the target repository.
