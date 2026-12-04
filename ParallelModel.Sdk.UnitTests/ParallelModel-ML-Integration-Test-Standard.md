# ParallelModel SDK — ML Integration Test Generation Standard

**Version:** 1.0  
**Scope:** `ParallelModel.Sdk.UnitTests` — future ML modules and revisions to existing ML integration tests  
**Reference implementation:** ModelSelection and the latest separate Impute.Text / Impute.Numerical tests (29 November 2026).

## 1. Purpose and interpretation

This document is a reusable instruction specification for generating future integration tests from supplied SDK modules, request models, controller contracts, existing tests, helpers, attributes and cache files. The objective is consistency of **test structure**, not automatic equivalence of different algorithms or API contracts.

The words **MUST**, **MUST NOT**, **SHOULD** and **MAY** distinguish mandatory generation rules, prohibited changes, preferred conventions and optional choices requiring evidence. Existing examples describe the supplied source snapshot; proposed conventions for future modules do not assert that those modules already implement them.

### 1.1 Priority of evidence

1. Explicit instructions for the current generation task.
2. The actual SDK client signatures, request/response models, controller and worker contract for the target module.
3. Current target test payloads, attributes, algorithm mappings, cache formats and output paths.
4. The actual supplied shared helpers and upstream cache entries.
5. The structural conventions in ModelSelection and Impute, documented here.

If these conflict, preserve the target contract and report the conflict. Do not invent a property, method, enum, artifact name, encryption argument, data type, output layout or supported algorithm to make the test resemble ModelSelection. A structurally similar test with an incorrect request is not acceptable.

### 1.2 Non-negotiable boundaries

- Keep each module's test cases, `TheoryData`, algorithm mappings and strongly typed SDK request initialisers inside its own test class.
- Keep `Run` as a readable, numbered integration workflow. Local functions for API request execution, retry and numbering belong inside `Run`, not in a new common workflow class.
- Reuse the supplied existing shared helpers. Do not modify them or introduce replacements unless explicitly requested.
- Do not create `SharedTestRequestHelper`, `TestJobHelper`, a new runner, workflow engine, base test class, request factory service, dependency injection layer or similar abstraction merely to reduce duplication.
- Module-specific helpers may resolve upstream cached artifacts and documented metadata; they MUST NOT contain algorithm payload definitions, algorithm send switches, SDK orchestration or assertions.
- Separate text and numerical tests, source folders, output folders and caches wherever the target module has distinct text/numerical contracts. Do not combine them or infer the data type at runtime to replace explicit requests.
- Save SDK responses directly using the existing helper. Do not create response projection models, response wrappers or synthetic summary responses. Cache records are permitted because they are handoff metadata, not API response replacements.
- No additional assertions, output-content verification, CSV validation, statistical checks or test summaries. The test must still surface actual API errors, terminal job failures, timeouts and missing required inputs; these are execution necessities, not added ML correctness tests.
- Preserve existing request parameters and semantics, including target, features, graph settings, evaluation, file format, input layout and algorithm-specific parameters. No silent tuning.
- Use explicit types for local variables (no `var`), readable full names, existing namespaces and async SDK calls. Do not add external packages solely for this refactor.

## 2. Reference sources and observed differences

| Source | Role |
|---|---|
| `2.ML.ModelSelection(10).cs` | Reference for algorithm list, theory expansion, eight-step Run, local RequestAsync, concrete generic request switch and grouped cache update |
| `Impute-Tests-Updated.zip` | Latest Impute source: separate tests, local request execution and reduced `ML.ImputeHelper.cs`; no SharedTestRequestHelper |
| `Helpers(4).zip` | Six existing helpers; authoritative method signatures and storage behaviour |
| `Attribute.zip` | Existing DatasetAttribute and FeatureSelectionAttribute |
| `CacheEntry.zip` | Existing DatasetCacheEntry and ModelSelectionCacheEntry |
| `Impute-Tests.zip` | Earlier generated archive used only for ModelSelectionAttribute and ImputeCacheEntry, which the latest update retains but does not repackage |
| `ml.datasets(1).json`, `ml.modelselection(5).json` | Observed cache schemas and upstream artifacts |

Do not use the older commented-out Impute tests or the earlier SharedTestRequestHelper-based revision as the preferred structure. The latest update explicitly removed that helper.

| Topic | ModelSelection reference | Latest Impute reference |
|---|---|---|
| Theory signature | dataset, algorithm | dataset, model-selection algorithm, imputer |
| Input | One dataset blob | Two existing split blobs, each submitted separately |
| Output folder | `model-selection/<dataset>/<algorithm>/<runId>` | `impute.text` or `impute.numerical` / dataset / selection / algorithm / runId / partition |
| Artifact discovery | Typed `result.ArtifactFiles` | `MLImputeHelper.GetArtifactPaths(result)` from explicit artifact lists in serialized result |
| Cache update | One entry per dataset/algorithm | Two partition entries replaced together per dataset/selection/algorithm |
| Retry | Local function; 404/408/409/429/5xx and selected transport exceptions | Local function scoped to partition; excludes 404 whose detail contains `job failed`; caps retry delays to deadline |
| Request fields | `AlgorithmType`, `AlgorithmParams` | `ClassifierType`, `ClassifierParams`, `DataType`, among other Impute fields |

These differences are real. Standardise responsibility and layout; do not copy one module's API properties into another. Existing ModelSelection and Impute implementations are integration tests, not evidence of every possible worker capability.

## 3. Project and folder organisation

### 3.1 Source files

```text
ParallelModel.Sdk.UnitTests/
├── 2.ML.ModelSelection.cs              # reference filename may differ in project
├── Attributes/
│   ├── DatasetAttribute.cs             # existing
│   ├── ModelSelectionAttribute.cs      # existing from Impute revision
│   └── FeatureSelectionAttribute.cs    # existing
├── Cache/
│   ├── DatasetCacheEntry.cs
│   ├── ModelSelectionCacheEntry.cs
│   └── ImputeCacheEntry.cs
├── Helpers/
│   ├── SharedEnvironmentHelper.cs
│   ├── SharedSendThrottle.cs
│   ├── SharedResponseHelper.cs
│   ├── SharedArtifactHelper.cs
│   ├── SharedCacheHelper.cs
│   ├── ML.DatasetHelper.cs
│   └── ML.ImputeHelper.cs
├── Models/                             # existing fixture/profile definitions
├── impute.text/
│   └── ML.Impute.Text.cs
├── impute.numerical/
│   └── ML.Impute.Numerical.cs
└── outputs/
    └── ...
```

The filenames above for shared helpers are the recommended logical locations; the supplied helper archive names match them. Do not rename existing project files just to match this tree. Both split test classes retain `namespace ParallelModel.Sdk.UnitTests;`. Folder placement does not imply a new namespace. Future split modules may use `<module>.text/ML.<Module>.Text.cs` and `<module>.numerical/ML.<Module>.Numerical.cs` when requested and supported. Do not create empty variant folders for a module that has no such variant.

### 3.2 Output directories

The source root is separate from the runtime output root. Use `SharedEnvironmentHelper.OutputDirectory` and `SharedEnvironmentHelper.CacheDirectory`. The supplied helper fixes the output root to:

```text
C:\GitHub\parallelmodel\ParallelModel.DotNet\ParallelModel.Sdk.UnitTests\outputs
```

Do not recompute it using `AppContext.BaseDirectory`, the current working directory or `bin/Debug/net10.0`. Do not introduce a second `.env` parser or independent output configuration. If a different machine requires a different root, report the existing helper's fixed path rather than silently changing it.

```text
outputs/
├── cache/
│   ├── ml.datasets.json
│   ├── ml.modelselection.json
│   ├── ml.impute.text.json
│   └── ml.impute.numerical.json
├── datasets/<dataset>/<runId>/
│   ├── *-result.json
│   └── artifacts/
├── model-selection/<dataset>/<algorithm>/<runId>/
│   ├── 001-request.json
│   ├── 002-send.json
│   ├── 003-status-001.json
│   ├── ...
│   ├── NNN-logs.json
│   ├── NNN-result.json
│   ├── NNN-extract-001.json
│   └── artifacts/
└── impute.text/<dataset>/<selection>/<algorithm>/<runId>/
    ├── train/
    │   ├── 001-request.json
    │   ├── 002-send.json
    │   ├── ...
    │   └── artifacts/
    └── test/
        ├── 001-request.json
        ├── 002-send.json
        ├── ...
        └── artifacts/
```

`impute.numerical` has the same internal directory layout as `impute.text`. File numbers shown are illustrative: polling and errors change actual sequence numbers. `runId` is a new `Guid.NewGuid().ToString("N")` per theory invocation, not the remote job ID. A partitioned invocation shares one run ID but each partition has its own response sequence and remote job. The artifact helper uses separate numeric indices, not response file numbers.

For a future pipeline stage, use its actual upstream identity dimensions to prevent unrelated cases colliding. A proposed extension is `<module>.<variant>/<dataset>/<upstream-algorithm-1>/.../<current-algorithm>/<runId>[/<partition>]`; do not apply this to an existing module whose established output path differs without explicit approval. For artifacts returned as nested paths, keep the full remote path in cache even when the local saved file is flattened by the existing helper.

## 4. Test class layout

A single test file owns one logical test class (or one text/numerical variant). In order:

1. SDK namespaces for the specific module, exceptions and authentication; existing Attributes, Cache, Helpers and Models namespaces.
2. Namespace `ParallelModel.Sdk.UnitTests`.
3. Existing xUnit `[Collection("...")]` and any existing class metadata.
4. Static send throttle and API timeout.
5. Explicit algorithm list.
6. `TheoryData` property and algorithm mapping function.
7. `[Theory]`, `[MemberData]`, upstream selection attributes and existing `[Trait]` if present.
8. Public `async Task Run(...)` containing the numbered workflow and local request execution functions.
9. Private module-local output-model initialiser if needed.
10. Private module-local strongly typed algorithm request switch.
11. Private module-local concrete generic request send function.

The target module may not require an algorithm switch (for example, a test for a single operation), but do not create artificial extra layers. Private output/request/send functions are legitimate exceptions to the “Run, mapping and theories only” rule: they are part of the test's algorithm definitions, not shared infrastructure. Do not extract them into a separate helper or file unless requested.

```csharp
// Layout illustration only; use the real module-specific SDK types.
[Collection("Impute")]
public sealed class ImputeText
{
    private static readonly SharedSendThrottle sendThrottle = new(TimeSpan.FromSeconds(12));
    private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(300);
    private static readonly string[] Algorithms = { "SimpleImputer" };

    public static TheoryData<string, string, string> ImputeRequests =>
        ModelSelectionAttribute.GetRequests(typeof(ImputeText), nameof(Run), ImputeAlgorithmsFor);

    private static string[] ImputeAlgorithmsFor(string datasetName) => Algorithms;

    [Theory]
    [Trait("Category", "Integration")]
    [MemberData(nameof(ImputeRequests))]
    [ModelSelectionAttribute("Fetch20Newsgroups", "TrainTestSplit")]
    public async Task Run(string datasetName, string selectionName, string name)
    {
        // 1–8: integration workflow; see section 7.
        // RequestAsync and retry rules stay local to this workflow.
    }

    // CreateImputeOutput: concrete output model.
    // SendImputeAsync: concrete SDK request initialisers by algorithm.
    // SendTypedImputeAsync<TRequest>: save request, call ImputeClient.SendAsync.
}
```

The skeleton is illustrative, not a compilable replacement. For a real generation return complete method bodies and only include SDK members that exist.

## 5. Attributes and theory-data generation

### 5.1 Responsibilities

Attributes declare upstream selections. They are not workflow engines, cache readers, algorithm registries or payload factories. Each attribute is reusable across modules consuming the same upstream identity. Use `AttributeUsage(AttributeTargets.Method, AllowMultiple = true)`, a sealed class, immutable properties, and a static `GetRequests` method. Resolve the public Run method through reflection, deduplicate full upstream tuples, invoke the test's supplied mapping delegate and append the current algorithm name last. `TheoryData` remains declared in the test.

The existing attributes perform case-sensitive tuple deduplication by default; preserve canonical spelling. Do not add new normalization or silently skip bad cases. Discovery should be deterministic and not require Azure access, live requests, mutable caches or secrets. Although SharedCacheHelper provides a synchronous `Read<T>` for future discovery, the existing attributes are explicitly declared and do not use it. Do not automatically convert discovery to cache-driven generation.

### 5.2 Existing contracts

| Attribute | Upstream parameters | TheoryData / Run arguments |
|---|---|---|
| DatasetAttribute | dataset | dataset, current algorithm |
| ModelSelectionAttribute | dataset, modelselection | dataset, modelselection, current algorithm |
| FeatureSelectionAttribute | dataset, modelselection, impute, preprocessing, featureselection | those five, then current algorithm |

If a preprocessing test directly consumes Impute output, a future `ImputeAttribute(dataset, modelselection, impute)` can be generated **only if no equivalent exists**. If feature selection directly consumes preprocessing output, a future `PreprocessingAttribute(dataset, modelselection, impute, preprocessing)` can be generated under the same condition. These are proposed examples, not declarations of available project files. Reuse FeatureSelectionAttribute for training tests consuming that exact chain. A module consuming a different chain must declare that actual identity, not assume every module requires feature selection or preprocessing.

### 5.3 Mapping and fallback rules

Keep `Algorithms` inside the test. The mapping method selects the allowed subset. Where there is no explicit mapping, use all algorithms in the test's own list. The fallback is not permission to include incompatible SDK algorithms; actual support and the chosen variant must already be established. Do not treat an explicitly empty mapping as fallback.

Actual ModelSelection mapping:

```csharp
public static TheoryData<string, string> ModelSelectionRequests =>
    DatasetAttribute.GetRequests(typeof(ModelSelection), nameof(Run), ModelSelectionAlgorithmsFor);

private static string[] ModelSelectionAlgorithmsFor(string datasetName) =>
    Algorithms.Where(algorithm => MLDatasetHelper.IsCompatible(datasetName, algorithm)).ToArray();
```

`MLDatasetHelper.IsCompatible` implements ModelSelection-specific assumptions (estimators, sparse restrictions, C/alpha parameter contracts). Do not reuse it as a universal training compatibility filter.

Actual Impute mapping:

```csharp
public static TheoryData<string, string, string> ImputeRequests =>
    ModelSelectionAttribute.GetRequests(typeof(ImputeNumerical), nameof(Run), ImputeAlgorithmsFor);

private static string[] ImputeAlgorithmsFor(string datasetName) => Algorithms;
```

Optional explicit per-dataset mapping pattern for future modules (algorithm names are illustrative, not new supported algorithms):

```csharp
private static string[] AlgorithmsFor(string datasetName) => datasetName switch
{
    "LoadDiabetes" => new[] { "SupportedRegressor" },
    "LoadBreastCancer" => new[] { "SupportedClassifier" },
    _ => Algorithms
};
```

Where compatibility differs by upstream selection rather than dataset alone, first inspect the attribute's delegate signature. The three existing attributes accept `Func<string, string[]>`, i.e. only the dataset name. Do not pretend they pass all upstream arguments. Use an existing compatible attribute, explicit theory data, or request approval before extending an existing attribute contract.

### 5.4 Case identity and examples

```csharp
// ModelSelection
[Dataset("Fetch20Newsgroups")]
[Dataset("LoadBreastCancer")]
[Dataset("LoadDiabetes")]

// ImputeText
[ModelSelectionAttribute("Fetch20Newsgroups", "TrainTestSplit")]

// ImputeNumerical
[ModelSelectionAttribute("LoadDiabetes", "TrainTestSplit")]
[ModelSelectionAttribute("LoadBreastCancer", "TrainTestSplit")]
```

Use the explicit `ModelSelectionAttribute` suffix as in the latest Impute tests, avoiding ambiguity with the test class named `ModelSelection`. The current text test yields one case, the numerical test eight cases, each Impute case submits two partition jobs if execution succeeds. Do not expand the dataset list based solely on all entries in `ml.datasets.json`; many model-selection artifacts are not usable split datasets. The current ModelSelection reference enables ten datasets and applies its compatibility filter across its 27 listed algorithms. Preserve the enabled/disabled cases from the target source unless asked to change coverage.

## 6. Existing helper contracts and ownership

These are the actual supplied signatures (optional cancellation tokens shown). Use exactly these APIs, not guessed `Test*` or `WaitToSendAsync` methods.

| Helper | Existing API | Responsibility |
|---|---|---|
| SharedEnvironmentHelper | `OutputDirectory`, `CacheDirectory`, `LoadEnvIfAvailable(string? filePath = null)`, `Required(string name)`, `RequiredGuid(string name)` | Load configuration and supply common paths |
| SharedSendThrottle | constructor `(TimeSpan minimumInterval)`, `WaitForSendSlotAsync(CancellationToken cancellationToken = default)` | Rate-limit send slots for this instance |
| SharedResponseHelper | `SaveAsync<T>(string directory, string fileName, T response, CancellationToken cancellationToken = default)` | Serialize original SDK response/request using runtime type |
| SharedResponseHelper | `SaveRawAsync(string directory, string fileName, byte[] responseBytes, CancellationToken cancellationToken = default)` | Save original bytes when available |
| SharedResponseHelper | `SaveExceptionAsync(string directory, string fileName, Exception exception, CancellationToken cancellationToken = default)` | Write exception text |
| SharedArtifactHelper | `SaveAsync(string outputDirectory, int artifactIndex, string artifactPath, byte[] bytes, CancellationToken cancellationToken = default)` → `Task<string>` | Save raw artifact bytes under artifacts directory |
| SharedCacheHelper | `Read<T>(string cacheDirectory, string cacheFileName)` → `T?` | Sync cache read |
| SharedCacheHelper | `ReadAsync<T>(string cacheDirectory, string cacheFileName, CancellationToken cancellationToken = default)` → `Task<T?>` | Async cache read |
| SharedCacheHelper | `SaveAsync<T>(string cacheDirectory, string cacheFileName, T value, CancellationToken cancellationToken = default)` | Replace cache content |
| SharedCacheHelper | `UpdateAsync<T>(string cacheDirectory, string cacheFileName, Func<T?, T> update, CancellationToken cancellationToken = default)` | Atomic read-modify-write using caller merge function |
| MLDatasetHelper | `LoadDatasetAsync(string datasetName, Guid modelId, string cacheDirectory, CancellationToken cancellationToken)` → `Task<DatasetFixture>` | Resolve actual dataset blob and saved metadata |
| MLDatasetHelper | `ResolveDatasetProfile(string datasetName)`, `IsCompatible(string datasetName, string algorithm)` | Existing dataset profiles and ModelSelection compatibility |
| MLImputeHelper | `LoadSelectionAsync(string datasetName, string selectionName, Guid datasetBlobId, string cacheDirectory, CancellationToken cancellationToken)` → `Task<IReadOnlyList<SelectionArtifact>>` | Resolve exact train/test artifacts from ModelSelection cache |
| MLImputeHelper | `GetArtifactPaths(ParallelModelImputeResultResponseModel result)` → `IReadOnlyList<string>` | Extract explicit artifact list from Impute result |

### 6.1 Shared helper restrictions

- `SharedEnvironmentHelper`: loads nearest `.env` without overriding existing environment variables; this is configuration, not a request builder.
- `SharedSendThrottle`: uses a semaphore and elapsed time; first slot immediate, subsequent slots separated by minimum interval. Separate static instances in separate classes do not implement a process-wide or cross-process rate limit. Preserve the reference 12-second slot interval unless explicitly changed.
- `SharedResponseHelper`: uses `response.GetType()` to serialize derived types; output is SDK object JSON, not guaranteed byte-for-byte original HTTP response. It does not inspect job status, filter fields or wrap responses. `SaveRawAsync` is only appropriate when actual response bytes are available.
- `SharedArtifactHelper`: creates `artifacts`, sanitizes the basename, prefixes with a three-digit index and saves bytes. It flattens nested paths. Do not independently unzip, parse, transform or re-save downloaded files unless the target contract explicitly requires it.
- `SharedCacheHelper`: camelCase JSON, case-insensitive property reads; returns default on missing file/directory, not on malformed JSON. `UpdateAsync` uses a per-path semaphore and temporary file followed by replacement. Its lock is in-process; do not claim cross-process safety. It does not know cache schema or merge keys.

### 6.2 Module-specific helper generation

Create a new module-specific helper only when the target needs a reusable upstream lookup or documented metadata extraction not already available. Prefer a small `internal static class` in `Helpers/ML.<Module>Helper.cs`. Name it `ML<Module>Helper` consistently with current code. Its data records, if needed, represent a fixture or artifact reference, not API responses.

A helper may:

- Read an existing cache using SharedCacheHelper and resolve exactly one matching upstream entry.
- Select the documented artifact paths by explicit names, preserving input blob IDs, partition and lineage.
- Read saved result metadata needed to construct a later request; use known property names and types.
- Return a lightweight artifact reference or existing fixture to the test.
- Extract artifact paths from an actual result representation where no typed property exists and the documented schema supports it.

A helper must not:

- Construct or send target algorithm requests, choose default strategies, decide evaluation mode, choose graphs, or infer numerical/categorical mode.
- Initialise a client, poll status, fetch logs, download files or own the integration workflow.
- Duplicate storage, JSON serializer configuration, `.env` parsing, request execution or throttling from existing helpers.
- Validate CSV contents, assert columns, substitute targets, calculate metrics or produce fake result metadata.

The name `MLImputeHelper.LoadSelectionAsync` reflects the current consumer; reuse it when a later test needs exactly the same model-selection lookup. Do not create a second identical lookup just because it is conceptually a ModelSelection helper. Conversely, it does not resolve Impute output; a future consumer of Impute must use the Impute cache schema, not this method to bypass Impute.

### 6.3 Metadata lineage

`MLDatasetHelper.LoadDatasetAsync` selects dataset by model ID and dataset name. It prefers `dataset.csv`, then `dataset.tsv`, then `dataset.npz`. It reads the run's saved `*-result.json` using the cache's `RunId`, recognizes `stats`/`Stats` and snake_case/PascalCase feature/target columns, excludes listed targets from features and resolves one target only when exactly one target is listed. If result metadata is absent it can return empty feature columns and a null target; do not invent them. It also accepts a legacy `response` wrapper for reading, but new test responses should not add wrappers.

For stages that change feature columns (feature extraction, decomposition, selection, indicator generation), dataset metadata alone may no longer describe the current table. Use the actual upstream stage's documented output metadata or explicit user-provided columns. If unavailable, report the missing handoff contract rather than silently selecting all CSV columns or assuming original feature names remain valid. Never use `partition` or `row_index` as a target because a label is missing. Do not copy `target!` from existing examples into a contract requiring a target without inspecting that contract; null-forgiving syntax does not supply a value.

## 7. Run workflow — eight numbered steps

The following is the normative organisational pattern. Exact typed SDK arguments and response classes must be taken from the target SDK. If a stage does not expose an operation, do not invent it to satisfy this outline; document the supported equivalent or omission.

### Step 1. Initialise client and output paths

```csharp
SharedEnvironmentHelper.LoadEnvIfAvailable();
CancellationToken cancellationToken = TestContext.Current.CancellationToken;
Guid modelId = SharedEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
string computeSize = SharedEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
string encryptionKey = SharedEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");
TimeSpan apiRequestTimeout = ApiTimeout;
TimeSpan pollingInterval = TimeSpan.FromSeconds(30);
ParallelModelClient parallelModelClient = new(new DefaultParallelModelAuthenticationOptions
{
    Region = SharedEnvironmentHelper.Required("PARALLELMODEL_REGION"),
    ClientId = SharedEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
    ClientSecret = SharedEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
    Timeout = TimeSpan.FromSeconds(90)
});
string runId = Guid.NewGuid().ToString("N");
string cacheDirectory = SharedEnvironmentHelper.CacheDirectory;
```

Allocate the output directory according to the actual module hierarchy. Call `Directory.CreateDirectory(Path.Combine(outputDirectory, "artifacts"));` and initialise `int responseFileNumber = 0;`. For partition jobs, allocate both inside the partition loop. Use the xUnit cancellation token for SDK operations, cache access, artifact writing, polling delays and throttling. Never print secrets or put authentication credentials or encryption keys into cache records. Request files preserve SDK model content; review access to saved artifacts and request diagnostics if a contract carries sensitive values. Do not change the existing response helper to implement redaction without instruction.

### Step 2. Read upstream cache and metadata

Determine the immediate input contract: one blob, two blobs in one job, or separate partition jobs. This is an API decision, not a structural choice. Read only the necessary caches. Resolve the actual upstream combination and blob IDs, not a random artifact, a previous job ID, or a locally generated GUID.

ModelSelection reads `DatasetFixture` and sends its blob. Impute reads `DatasetFixture` for metadata and lineage, then uses `MLImputeHelper.LoadSelectionAsync` to obtain the split blob IDs. The original dataset blob is not sent as the Impute input. `train_indices.csv`, `test_indices.csv`, `fold_assignments.csv`, `parameter_candidates.csv` and `model.joblib` are not partition tables. The existing helper resolves exact root `train.csv`/`train.tsv` and `test.csv`/`test.tsv` and matches the dataset blob ID. It intentionally does not support fold-only algorithms. Do not select the first arbitrary CSV or use `Contains("train")`.

If a cache is missing or no exact required artifact exists, surface that dependency failure with context. Do not submit a request with an empty GUID, silently skip a declared theory, rerun an upstream stage, switch to a different dataset or guess metadata.

For single-input partition jobs, iterate the two source artifacts and accumulate output cache records. For dual-input SDKs, construct one request with both actual input fields, one job and one lifecycle. Do not always loop train/test simply because Impute does. For train-only contracts, submit one job with the documented training input. No fabricated test blob.

### Step 3. Send strongly typed request and save original response

```csharp
await sendThrottle.WaitForSendSlotAsync(cancellationToken);
string requestFileName = $"{++responseFileNumber:000}-request.json";
ParallelModelModelSelectionSendResponseModel sendResponse = await RequestAsync("send",
    () => SendSelectionAsync(name, parallelModelClient, modelId, dataset, computeSize,
        encryptionKey, cancellationToken, outputDirectory, requestFileName));
Guid jobId = sendResponse.JobId;
```

The private module-local `SendSelectionAsync` (or target equivalent) selects and constructs the concrete request. Its typed sender saves the request immediately before submitting it. `RequestAsync` saves the returned send response, then the job ID is used in later SDK calls. Do not retry submission automatically on timeout or transient error unless the target exposes a documented idempotency contract or explicit instruction; it may create duplicate jobs. Both reference tests use the default one send attempt.

### Step 4. Poll status and save each response

Use the actual SDK status response type and status field. The reference tests check the `.Success` subtype; preserve equivalent error handling where the SDK differs. Record each response before interpreting status. Start the reference ten-minute deadline after send. Poll every 30 seconds, unless the target explicitly requires a different setting.

Recognized success statuses in both references: `success`, `succeeded`, `completed`. Recognized failure statuses: `error`, `failed`, `cancelled`, `canceled`, `deadletter`, `dead-lettered`, `deadlettered`, `dead_letter`, `dead-letter`. Normalize with `ToLowerInvariant()` as the references do. Other statuses remain pending until deadline. On a terminal job failure, attempt logs once, retain saved diagnostics, and throw the actual job failure; do not proceed to result, artifact extraction or cache publication. Non-success SDK status response fails the test. Do not implement a silent infinite loop or assert output metrics.

ModelSelection currently makes one request per status iteration; Impute allows transient status retries inside its status deadline. Preserve the existing policy of the target test. For a new test, use a bounded policy compatible with the actual API. The deadlines in the reference code control retry/poll loops, not necessarily a strict wall-clock cap for in-flight calls (which have their own timeout).

### Step 5. Retrieve logs

Use the module's actual logs method (`LogAsync` in both references), and save the original response. Reference policy: up to ten attempts on transient exceptions, stop immediately after a successful call. Do not repeatedly call logs after a success, and do not parse logs to synthesize a job response. A transient log failure after retries may be tolerated so that result retrieval continues, matching existing tests. Non-transient failures and cancellation are not silently ignored. Terminal job failure logging is separate from normal success logging.

### Step 6. Retrieve result

Call the actual `ResultAsync` signature using model ID, job ID, compute size, key and cancellation token where required. Save response as received. The references use `maximumAttempts: int.MaxValue` with a five-minute retry deadline; this is not permission for unbounded retries. Do not replace result JSON with an artifact manifest or statistics DTO. Use result data only for subsequent required input resolution (e.g. declared artifacts).

### Step 7. Extract and download each artifact

Use typed `result.ArtifactFiles` when available, as ModelSelection does. The supplied Impute helper instead serializes the actual result type and finds explicit `artifact_files` / `ArtifactFiles` arrays. This is not a universal recursive search for strings; only use it when the target response contract supports such lists. Do not infer artifact names from algorithm names. Preserve returned artifact order for local numbering; cache records may be sorted by original path.

For every returned artifact, perform these actions in order:

1. `ExtractAsync` using the original artifact path and documented input/output key arguments.
2. Save extract SDK response. Read `UploadedBlobId` where that is the actual property.
3. `DownloadBytesAsync` using that extracted blob ID, not the initial input blob or the job ID in its place.
4. `SharedArtifactHelper.SaveAsync` with the 1-based artifact index, remote artifact path and bytes.
5. Accumulate artifact cache entry containing the remote path and blob ID.

Both reference tests use up to five attempts for transient extract/download errors. Binary download uses `saveJson: false`; do not serialize bytes as base64 JSON or save fake download responses. Keep all returned artifacts, including result JSON, models and indices, even when only one table is used downstream. No added verification or content conversion.

### Step 8. Save cache entries

Only after all required jobs and artifact downloads for the logical theory invocation succeed, build the module's grouped cache entry or entries and publish them through `SharedCacheHelper.UpdateAsync`. Do not replace the entire cache with one theory's output. Do not remove earlier good entries before successful completion. Preserve other dataset/algorithm combinations. If a partition job fails after another completed, its responses and files remain on disk but the pair is not published (current Impute semantics). No rollback or deletion of unrelated files.

For variants use separate cache filenames. For a paired job producing both tables, the target schema may group both artifacts in one entry; do not add a partition field unless there are separate entries or a documented partition identity. The cache is not a job-status dashboard. Avoid saving SDK response bodies into it.

## 8. Local request execution and retry policy

Keep the private request executor inside `Run`. In partitioned tests put it inside the partition loop so it captures the correct output path and response counter. It is not `SharedTestRequestHelper`. The local executor awaits the supplied SDK delegate, saves each successful response using the existing storage helper, saves exceptions as text, applies bounded retries for selected transient errors and rethrows when retries terminate. Save operations are outside the SDK retry `try` block in both latest references, so a failed response write is not retried as a remote request.

Reference settings (do not silently overwrite target settings):

| Setting | Reference |
|---|---|
| Authentication timeout | 90 seconds |
| SDK request timeout | 300 seconds |
| Worker `RequestTimeoutSeconds` | 300 in shown payloads; independent of polling deadline |
| Send slot interval | 12 seconds |
| Poll interval | 30 seconds |
| Status deadline | 10 minutes |
| Result retry deadline | 5 minutes |
| Logs | Up to 10 attempts, stop on success |
| Extract/download | Up to 5 attempts |
| Send | 1 attempt |

Transient handling in latest Impute: HTTP 408/409/429/5xx, 404 except when API exception detail contains `job failed` (case-insensitive), and HttpRequestException, TimeoutException, TaskCanceledException. This is a module-specific improvement over ModelSelection's unconditional transient 404. Do not infer that every 404 is transient or that every API exception carries a Detail property in a different SDK version. Preserve cancellation propagation. Do not introduce `Thread.Sleep`, fire-and-forget operations, or hidden parallel loops. A concrete local function excerpt from the latest Impute test appears in Appendix C.

## 9. Strongly typed algorithm request generation

### 9.1 Source of truth

Read the actual target `*.Models.Requests` definitions and SDK client's generic constraint. If supplied, compare controller request DTO and worker payload. Prefer exact SDK request classes and nested input/parameter/output types. Do not invent new request classes merely to accommodate an assumed schema. Keep initialisers in the test's private `Send<Module>Async` method or equivalent, with one explicit switch branch per enabled algorithm. Output models may be constructed by a small private method in the same test class if the contract shares them.

The concrete generic sender is critical: a marker interface may serialize as `{}` if the SDK serializer uses the declared type. Do not assign all branches to an `IParallelModel...SendRequest` variable and submit that variable. Preserve concrete generic type inference through the call in each branch. Do not use anonymous objects or dictionaries as replacement request payloads where strongly typed SDK models exist. `SaveAsync` uses runtime type, but that alone does not guarantee the SDK transport's generic serialization behaviour.

### 9.2 Actual Impute payload decisions

| Variant | Algorithm | Specific parameters in latest reference |
|---|---|---|
| Text | SimpleImputer | categorical; strategy `most_frequent`; AddIndicator false; KeepEmptyFeatures true |
| Numerical | SimpleImputer | numeric; strategy `mean`; AddIndicator false; KeepEmptyFeatures true |
| Numerical | KNNImputer | NNeighbors 3; Weights `uniform`; AddIndicator false |
| Numerical | IterativeImputer | MaxIter 5; InitialStrategy `mean`; RandomState 42; AddIndicator false |
| Numerical | MissingIndicator | Features `all`; Sparse false; ErrorOnNew false |

Shared fields in these reference requests: actual partition `InputBlobId`, `ClassifierType`, concrete `ClassifierParams`, explicit `DataType`, feature columns from dataset fixture, source file format, missing tokens `"", "NA", "NaN", "nan", "null", "?"`, `TargetColumn`, `KeepOtherColumns = true`, `Evaluation = null`, `GenerateGraphs = false`, concrete output model, `RequestTimeoutSeconds = 300`. Text MissingIndicator is not enabled. Do not add it simply because a numeric variant has it.

The latest Impute code uses explicit `Evaluation = null` because the inputs are already split. This does not prove serialization omits null or that a worker with different semantics will not split. Verify target SDK/worker if changing evaluation. Impute currently submits train and test independently using the single-input SDK. This is not a fit-on-training/transform-test pipeline and may learn statistics separately; do not represent it as leakage-safe model evaluation. If a later production workflow needs fit/transform, that requires a supported worker/API contract, not a structural test refactor.

ModelSelection uses concrete `AlgorithmType` values such as `check_cv`, plus nested `AlgorithmParams`. Its cache uses `CheckCv` as the theory name, not `check_cv`. Do not derive service algorithm strings by universal camelCase/snake_case conversion; preserve exact literals from request model/contract. Do not infer that `ClassifierType` always means classification (Impute uses it for imputation algorithms).

### 9.3 New module checklist before generating requests

For every enabled algorithm establish the exact SDK request type, generic send signature, input field(s), whether one or two input blobs are accepted, actual artifact format, target requirement, feature list source, service algorithm identifier, nested parameter model, parameter values, evaluation contract, output type, graph options, encryption arguments and timeout contract. Prefer preserving existing test payloads verbatim; absent payloads require evidence from the actual SDK/worker, and proposed values should be explicitly disclosed. Do not add properties from an earlier API version merely because their names look familiar.

## 10. Cache entry generation and handoff contracts

### 10.1 Common requirements

Place cache record types in `Cache/` with namespace `ParallelModel.Sdk.UnitTests.Cache`. Use sealed records, explicit types, `IReadOnlyList<...ArtifactCacheEntry>` and a filename constant. Follow existing naming/camelCase schema; `SharedCacheHelper` supplies camelCase serialization. Existing ModelSelection uses explicit JsonPropertyName attributes; Dataset and Impute rely on the helper naming policy. Do not add attributes unnecessarily to existing records. Keep the original API artifact path and actual `Guid BlobId`, not a local numbered filename. Cache entries capture identity and handoff metadata, not projected responses or artifact contents.

Reference cache contracts:

| Cache | Entry properties | Existing logical identity |
|---|---|---|
| ml.datasets.json | Dataset, AlgorithmType, ModelId, JobId, RunId, Artifacts | lookup by ModelId + Dataset |
| ml.modelselection.json | Dataset, Algorithm, InputBlobId, Artifacts | update by Dataset + Algorithm; input lineage checked when Impute reads |
| ml.impute.text.json / ml.impute.numerical.json | Dataset, ModelSelection, Algorithm, Partition, InputBlobId, JobId, RunId, Artifacts | update group by Dataset + ModelSelection + Algorithm; partition identifies entry within group |

All artifacts are nested `{ artifactPath, blobId }` records. Do not reuse obsolete flat entries with `blobId` on the parent. Do not silently add missing `ModelId` or `JobId` to ModelSelection's schema: it does not currently include these. For new schemas, include job ID, run ID, model ID and input blob ID(s) when available and necessary for traceability, but define them deliberately and agree with downstream readers. Existing cache shapes are not all identical. ModelSelection and Impute merge keys are not multi-model-safe by themselves; the existing code matches dataset/algorithm groups and may overwrite across models sharing the same output root. Report this limitation; do not quietly change the key or schema during a structural refactor.

### 10.2 Illustrative cache JSON

The UUIDs and run ID below are placeholders, not actual blob IDs; never use them in live tests.

```json
[
  {
    "dataset": "Fetch20Newsgroups",
    "algorithm": "TrainTestSplit",
    "inputBlobId": "11111111-1111-1111-1111-111111111111",
    "artifacts": [
      { "artifactPath": "train.csv", "blobId": "22222222-2222-2222-2222-222222222222" },
      { "artifactPath": "test.csv", "blobId": "33333333-3333-3333-3333-333333333333" }
    ]
  }
]
```

Impute uses one entry per partition, with both entries sharing the run ID; real job IDs and extracted artifact IDs differ. Example shape (artifact names depend on the result; shown names are illustrative):

```json
[
  {
    "dataset": "Fetch20Newsgroups",
    "modelSelection": "TrainTestSplit",
    "algorithm": "SimpleImputer",
    "partition": "train",
    "inputBlobId": "22222222-2222-2222-2222-222222222222",
    "jobId": "44444444-4444-4444-4444-444444444444",
    "runId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "artifacts": [
      { "artifactPath": "imputed.csv", "blobId": "55555555-5555-5555-5555-555555555555" }
    ]
  },
  {
    "dataset": "Fetch20Newsgroups",
    "modelSelection": "TrainTestSplit",
    "algorithm": "SimpleImputer",
    "partition": "test",
    "inputBlobId": "33333333-3333-3333-3333-333333333333",
    "jobId": "66666666-6666-6666-6666-666666666666",
    "runId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "artifacts": [
      { "artifactPath": "imputed.csv", "blobId": "77777777-7777-7777-7777-777777777777" }
    ]
  }
]
```

### 10.3 Designing a new stage cache

Only generate a cache entry if no existing equivalent schema exists. Establish the immediate upstream stage and all dimensions that distinguish cases. For example, a future numerical preprocessing cache consuming the Impute pair might include Dataset, ModelSelection, Impute, Algorithm and Partition, plus actual input/job/run/artefact identifiers. A downstream feature selection cache may additionally require Preprocessing. A supervised training cache may require FeatureSelection. These are conditional examples, not required fields for every module. A dual-input stage may need explicit `TrainBlobId` and `TestBlobId` rather than `InputBlobId`; use the target's real input shape. An unsupervised stage may consume a train-only table and not use a test blob at all.

Choose a filename from the actual stage/variant naming convention (`ml.<stage>.text.json`, `ml.<stage>.numerical.json` when applicable). Keep schema and file constants in the record, not scattered string literals in consumers. Design update keys to cover the full upstream selection + algorithm, including variant through separate cache files. If multiple folds, models or parameter configurations need to coexist, explicitly decide their identity and migration impact; do not infer such support from the simple current schema. Retain every remote artifact from the completed result.

### 10.4 Merge and atomic publication

Use `SharedCacheHelper.UpdateAsync<List<TCacheEntry>>`. Its callback is synchronous, reads existing list (or creates empty list), removes exactly the group being replaced, adds current entries, and returns deterministically ordered entries. Do not call `SaveAsync` on a single-entry list to update a shared cache. Do not implement independent locks or temp-file serialization; the helper already handles them. For multi-partition group updates, remove the old group and add both new records in one callback. Sorting is not identity; match the relevant fields with canonical case or the reference's `StringComparison.OrdinalIgnoreCase`.

### 10.5 Downstream lookup, migration and stale results

Downstream readers must know the cache filename, schema, group identity and exact output artifact(s). Read the correct variant cache; never fall back from text to numerical because a file is absent. For separate partition entries resolve both by their declared partition and upstream combination. When lineage is available, compare actual upstream IDs to detect a regenerated dataset or replaced stage. Do not bypass the selected intermediate stage by retrieving a dataset blob directly. If required artifact paths differ, inspect the actual result/worker contract. If schema changes are explicitly authorised, document migration and reader updates; avoid overwriting existing old caches with incompatible records. Cache files are not automatically compatible across versions.

## 11. Pipeline dependency planning for future modules

The following is a proposed planning aid, not an instruction to fabricate a single mandatory pipeline:

```text
Dataset → ModelSelection (split) → Impute.Text or Impute.Numerical
                                     ↓
                              actual next stage
                       (e.g. preprocessing/feature extraction)
                                     ↓
                      optional selection/decomposition/training
```

Before generating a new test, identify its actual immediate upstream output. Numerical scaling may use imputed numeric data; text feature extraction may use raw/imputed text; decomposition can accept different input types depending on algorithm and implementation; some clustering jobs need only train input. These cases cannot be inferred from the module name or the ModelSelection test. A feature extraction stage may convert text to numerical output; preserve the actual lineage rather than treating the original text fixture as numerical automatically. Do not force a pipeline stage that the supplied contract does not use. Do not create missing stages, run other tests internally or rely on xUnit collection names to enforce order across stages. `[Collection]` groups tests; it is not a dependency scheduler. Run prerequisite test groups before consumers as needed.

## 12. Generation deliverables and acceptance

For a normal target-module generation, deliver only changed/new files needed for the request, ideally in a ZIP preserving project-relative paths. Include two test source files when text/numerical variants are requested, any genuinely missing attribute, a genuinely needed cache entry and a minimal module lookup helper if necessary. Do not bundle unchanged shared helpers as replacement files unless requested. Do not include old test files under duplicate classes, obsolete helpers or build artifacts. Keep the existing namespaces and collection names unless explicitly changed. If removing a helper, state which file can be deleted and that other references should be checked before deletion.

Before delivery, perform source-level checks (these are generation checks, **not assertions to insert into tests**):

- Each `[MemberData]` points to an existing public static theory property; its row arity/order matches `Run`.
- Every enabled algorithm has a concrete switch branch and valid SDK types; no dead or guessed branches.
- Existing algorithm parameters are preserved; changes explicitly authorised are listed.
- Attributes exist exactly once and do not collide with a test class.
- Cache constants match the actual expected files; group identity and artifact arrays match downstream readers.
- All required input IDs come from the correct upstream artifact and variant.
- Output root comes from SharedEnvironmentHelper; partition jobs have separate output counters and directories.
- SDK calls, retry logic, timeouts, status types, cancellation tokens and generic constraints match target source.
- Requests/responses are saved using the supplied helper; all artifacts downloaded and saved using the supplied helper.
- Cache updates happen only after required successful work and preserve unrelated entries.
- No new assertions, validations, shared workflow abstractions, response DTOs, hidden dataset selections or secrets.
- No references to removed `SharedTestRequestHelper` remain.
- If the project/SDK is available, compile and report compiler results. Do not claim a successful build, live Azure run or worker verification based only on code inspection.

If a required contract is missing, identify the exact unresolved field/signature and what could not be verified. Return the supported portion or a clearly marked template rather than presenting invented code as production-ready. Report any assumptions, limitations, changes and files that must be replaced. This standard itself does not change or compile any test source.

## 13. Reusable generation prompt

Use the following instructions with the target SDK module, original tests, applicable controllers/workers, existing cache examples and current helper/attribute archives:

> Generate or refactor the requested ParallelModel ML integration tests using this standard. Use ModelSelection and the latest Impute.Text and Impute.Numerical tests for structural guidance only. Inspect the target SDK and preserve its actual contracts and existing request values. Do not infer unsupported properties, algorithms, input shape, targets, metadata, evaluation, artifact paths or data types. Keep each test's algorithm list, mapping, TheoryData, attributes, eight-step Run, strongly typed request initialisers and typed send method in its own test class. Keep RequestAsync and retry functions local to Run; do not generate SharedTestRequestHelper or any shared workflow runner. Reuse existing helpers unchanged. Generate only missing reusable attributes, cache entry models and module-specific upstream lookup helpers where required. Where text and numerical variants are requested, place tests in separate source folders and use separate output/cache paths. Save original SDK responses and every returned artifact through existing helpers. Update grouped cache entries atomically only after all required work succeeds. Do not add assertions or verification of artifact contents. Preserve explicit mappings; when a mapping has no entry, use the test's declared algorithm list where supported. Return complete files in a ZIP with relative paths, a concise change summary and all verification limitations. Do not make unrelated architectural changes.

---

## Appendix A. Exact reference attribute implementations

The following are reproduced from the supplied source archives. Reuse existing files rather than generating duplicates. New attribute definitions should follow the same constructor/property/full-tuple/dataset-mapping pattern when their actual upstream identity requires it.

### DatasetAttribute.cs

```csharp
using System;
using System.Linq;
using System.Reflection;
using Xunit;

namespace ParallelModel.Sdk.UnitTests.Attributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class DatasetAttribute(string dataset) : Attribute
    {
        public string Dataset { get; } = dataset;

        public static TheoryData<string, string> GetRequests(
            Type testType, string methodName, Func<string, string[]> algorithmsFor)
        {
            MethodInfo method = testType.GetMethod(methodName)
                ?? throw new MissingMethodException(testType.FullName, methodName);

            TheoryData<string, string> requests = new();
            foreach (DatasetAttribute datasetAttribute in method
                .GetCustomAttributes<DatasetAttribute>()
                .DistinctBy(attribute => attribute.Dataset))
            {
                foreach (string algorithm in algorithmsFor(datasetAttribute.Dataset))
                    requests.Add(datasetAttribute.Dataset, algorithm);
            }

            return requests;
        }
    }
}
```

### FeatureSelectionAttribute.cs

```csharp
using System;
using System.Linq;
using System.Reflection;
using Xunit;

namespace ParallelModel.Sdk.UnitTests.Attributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class FeatureSelectionAttribute(string dataset, string modelselection,
        string impute, string preprocessing, string featureselection) : Attribute
    {
        public string Dataset { get; } = dataset;
        public string ModelSelection { get; } = modelselection;
        public string Impute { get; } = impute;
        public string Preprocessing { get; } = preprocessing;
        public string FeatureSelection { get; } = featureselection;

        public static TheoryData<string, string, string, string, string, string> GetRequests(
            Type testType, string methodName, Func<string, string[]> algorithmsFor)
        {
            MethodInfo method = testType.GetMethod(methodName)
                ?? throw new MissingMethodException(testType.FullName, methodName);

            TheoryData<string, string, string, string, string, string> requests = new();
            foreach (FeatureSelectionAttribute featureSelectionAttribute in method
                .GetCustomAttributes<FeatureSelectionAttribute>()
                .DistinctBy(attribute => (attribute.Dataset, attribute.ModelSelection, attribute.Impute,
                    attribute.Preprocessing, attribute.FeatureSelection)))
            {
                foreach (string algorithm in algorithmsFor(featureSelectionAttribute.Dataset))
                    requests.Add(featureSelectionAttribute.Dataset, featureSelectionAttribute.ModelSelection,
                        featureSelectionAttribute.Impute, featureSelectionAttribute.Preprocessing,
                        featureSelectionAttribute.FeatureSelection, algorithm);
            }

            return requests;
        }
    }
}
```

### ModelSelectionAttribute.cs

```csharp
using System.Reflection;
using Xunit;

namespace ParallelModel.Sdk.UnitTests.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ModelSelectionAttribute(string dataset, string modelselection) : Attribute
{
    public string Dataset { get; } = dataset;
    public string ModelSelection { get; } = modelselection;

    public static TheoryData<string, string, string> GetRequests(
        Type testType, string methodName, Func<string, string[]> algorithmsFor)
    {
        MethodInfo method = testType.GetMethod(methodName)
            ?? throw new MissingMethodException(testType.FullName, methodName);
        TheoryData<string, string, string> requests = new();
        foreach (ModelSelectionAttribute attribute in method.GetCustomAttributes<ModelSelectionAttribute>()
            .DistinctBy(attribute => (attribute.Dataset, attribute.ModelSelection)))
        {
            foreach (string algorithm in algorithmsFor(attribute.Dataset))
                requests.Add(attribute.Dataset, attribute.ModelSelection, algorithm);
        }
        return requests;
    }
}
```

## Appendix B. Exact reference cache records

These are the current grouped schemas, not new models to insert into test files.

### DatasetCacheEntry.cs

```csharp
namespace ParallelModel.Sdk.UnitTests.Cache;

public sealed record DatasetCacheEntry(
    string Dataset,
    string AlgorithmType,
    Guid ModelId,
    Guid JobId,
    string RunId,
    IReadOnlyList<DatasetArtifactCacheEntry> Artifacts)
{
    public const string FileName = "ml.datasets.json";
}

public sealed record DatasetArtifactCacheEntry(
    string ArtifactPath,
    Guid BlobId);
```

### ModelSelectionCacheEntry.cs

```csharp
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.UnitTests.Cache;

public sealed record ModelSelectionCacheEntry(
    [property: JsonPropertyName("dataset")] string Dataset,
    [property: JsonPropertyName("algorithm")] string Algorithm,
    [property: JsonPropertyName("inputBlobId")] Guid InputBlobId,
    [property: JsonPropertyName("artifacts")] IReadOnlyList<ModelSelectionArtifactCacheEntry> Artifacts)
{
    public const string FileName = "ml.modelselection.json";
}

public sealed record ModelSelectionArtifactCacheEntry(
    [property: JsonPropertyName("artifactPath")] string ArtifactPath,
    [property: JsonPropertyName("blobId")] Guid BlobId);
```

### ImputeCacheEntry.cs

```csharp
namespace ParallelModel.Sdk.UnitTests.Cache;

public sealed record ImputeCacheEntry(
    string Dataset,
    string ModelSelection,
    string Algorithm,
    string Partition,
    Guid InputBlobId,
    Guid JobId,
    string RunId,
    IReadOnlyList<ImputeArtifactCacheEntry> Artifacts)
{
    public const string TextFileName = "ml.impute.text.json";
    public const string NumericalFileName = "ml.impute.numerical.json";
}

public sealed record ImputeArtifactCacheEntry(string ArtifactPath, Guid BlobId);
```

## Appendix C. Exact latest Impute local request execution

Place this inside the partition workflow in Run (captured variables are defined earlier in that workflow). For an unpartitioned module, scope it to Run instead. Do not extract it to a new helper.

### Local functions

```csharp
// Local request execution, scoped to this partition.
string NextFileName(string stage, string extension = "json") =>
    $"{++responseFileNumber:000}-{stage}.{extension}";

async Task<T> RequestAsync<T>(string stage, Func<Task<T>> request,
    int maximumAttempts = 1, bool saveJson = true, DateTimeOffset? retryDeadline = null)
{
    for (int attempt = 1; ; attempt++)
    {
        T response;
        try
        {
            response = await request();
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            await SharedResponseHelper.SaveExceptionAsync(outputDirectory,
                NextFileName($"{stage}-attempt-{attempt:000}-error", "txt"), exception, cancellationToken);
            if (attempt >= maximumAttempts || !IsTransient(exception) ||
                (retryDeadline.HasValue && DateTimeOffset.UtcNow >= retryDeadline.Value))
                throw;
            TimeSpan delay = pollingInterval;
            if (retryDeadline.HasValue)
            {
                TimeSpan remaining = retryDeadline.Value - DateTimeOffset.UtcNow;
                if (remaining <= TimeSpan.Zero)
                    throw;
                if (remaining < delay)
                    delay = remaining;
            }
            await Task.Delay(delay, cancellationToken);
            if (retryDeadline.HasValue && DateTimeOffset.UtcNow >= retryDeadline.Value)
                throw;
            continue;
        }
        if (saveJson)
            await SharedResponseHelper.SaveAsync(outputDirectory, NextFileName(stage), response, cancellationToken);
        return response;
    }
}

static bool IsTransient(Exception exception) => exception is ParallelModelApiException apiException
    ? (int)apiException.StatusCode == 404
        ? !(apiException.Detail ?? string.Empty).Contains("job failed", StringComparison.OrdinalIgnoreCase)
        : (int)apiException.StatusCode is 408 or 409 or 429 or >= 500
    : exception is System.Net.Http.HttpRequestException or TimeoutException or TaskCanceledException;
```

## Appendix D. Exact latest Impute.Text request definitions

These methods belong in ImputeText, not MLImputeHelper. Numerical has its own separate concrete request branches. They illustrate concrete request typing and are not a generic substitute for another SDK contract.

### ImputeText private methods

```csharp
private static ParallelModelImputeOutputModel CreateImputeOutput(string algorithm, string inputArtifact) => new()
{
    Name = $"impute-{algorithm}-{Path.GetFileNameWithoutExtension(inputArtifact)}.zip",
    Description = $"Impute {algorithm} on ModelSelection artifact {inputArtifact}",
    RecordType = "Generic",
    AccessTier = "Hot",
    Tags = new List<string> { "impute", "model-selection", "integration-tests", algorithm }
};

private static async Task<ParallelModelImputeSendResponseModel> SendImputeAsync(
    string algorithm, ParallelModelClient client, Guid modelId, MLImputeHelper.SelectionArtifact source,
    DatasetFixture dataset, string size, string key, TimeSpan timeout,
    string outputDirectory, string requestFileName, CancellationToken token)
{
    List<string> features = dataset.FeatureColumns.ToList();
    string? targetColumn = dataset.TargetColumn;
    List<string> missingTokens = new() { "", "NA", "NaN", "nan", "null", "?" };
    // Preserve each request's concrete SDK type for serialization.
    return algorithm switch
    {
        "SimpleImputer" => await SendTypedImputeAsync(client, modelId, outputDirectory, requestFileName,
                new SimpleImputerJobSendRequestModel
                {
                    Input = new SimpleImputerJobSendRequestModel.SimpleImputerInputModel
                    {
                        InputBlobId = source.BlobId,
                        ClassifierType = "SimpleImputer",
                        ClassifierParams = new SimpleImputerJobSendRequestModel.SimpleImputerClassifierParamsModel
                        {
                            Strategy = "most_frequent",
                            AddIndicator = false,
                            KeepEmptyFeatures = true
                        },
                        DataType = "categorical",
                        FeatureColumns = features,
                        FileFormat = source.FileFormat,
                        MissingTokens = missingTokens,
                        TargetColumn = targetColumn!,
                        KeepOtherColumns = true,
                        Evaluation = null,
                        GenerateGraphs = false
                    },
                    Output = CreateImputeOutput("SimpleImputer", source.ArtifactPath),
                    RequestTimeoutSeconds = 300
                }, size, key, timeout, token),
        _ => throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm,
            "Unsupported Impute algorithm in integration test.")
    };
}

private static async Task<ParallelModelImputeSendResponseModel> SendTypedImputeAsync<TRequest>(
    ParallelModelClient client, Guid modelId, string outputDirectory, string requestFileName,
    TRequest request, string computeSize, string key, TimeSpan timeout, CancellationToken token)
    where TRequest : class, IParallelModelImputeSendRequest
{
    await SharedResponseHelper.SaveAsync(outputDirectory, requestFileName, request, token);
    return await client.ImputeClient.SendAsync(modelId, request, computeSize, key, key, timeout, token);
}
```

## Appendix E. Exact Impute grouped cache update

The numerical variant uses `ImputeCacheEntry.NumericalFileName` instead. No cache helper modification is needed.

### Step 8

```csharp
// 8. Atomically replace both partitions after both jobs and downloads complete.
await SharedCacheHelper.UpdateAsync<List<ImputeCacheEntry>>(cacheDirectory,
    ImputeCacheEntry.TextFileName, existingEntries =>
    {
        List<ImputeCacheEntry> entries = existingEntries ?? new();
        entries.RemoveAll(entry => string.Equals(entry.Dataset, datasetName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(entry.ModelSelection, selectionName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(entry.Algorithm, name, StringComparison.OrdinalIgnoreCase));
        entries.AddRange(cacheEntries);
        return entries.OrderBy(entry => entry.Dataset, StringComparer.Ordinal)
            .ThenBy(entry => entry.ModelSelection, StringComparer.Ordinal)
            .ThenBy(entry => entry.Algorithm, StringComparer.Ordinal)
            .ThenBy(entry => entry.Partition, StringComparer.Ordinal).ToList();
    }, cancellationToken);
```

## Appendix F. Exact reduced MLImputeHelper

This is the latest helper from the updated archive. It contains no request construction or job execution.

### ML.ImputeHelper.cs

```csharp
using ParallelModel.Sdk.ML.Impute.Models;
using ParallelModel.Sdk.UnitTests.Cache;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers;

internal static class MLImputeHelper
{
    internal sealed record SelectionArtifact(string Partition, string ArtifactPath, Guid BlobId)
    {
        public string FileFormat => Path.GetExtension(ArtifactPath).TrimStart('.').ToLowerInvariant();
    }

    internal static async Task<IReadOnlyList<SelectionArtifact>> LoadSelectionAsync(
        string datasetName, string selectionName, Guid datasetBlobId, string cacheDirectory,
        CancellationToken cancellationToken)
    {
        List<ModelSelectionCacheEntry> entries = await SharedCacheHelper.ReadAsync<List<ModelSelectionCacheEntry>>(
            cacheDirectory, ModelSelectionCacheEntry.FileName, cancellationToken)
            ?? throw new FileNotFoundException("Run the ModelSelection tests first.",
                Path.Combine(cacheDirectory, ModelSelectionCacheEntry.FileName));
        ModelSelectionCacheEntry selection = entries.Single(entry =>
            string.Equals(entry.Dataset, datasetName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(entry.Algorithm, selectionName, StringComparison.OrdinalIgnoreCase) &&
            entry.InputBlobId == datasetBlobId);

        // Select the actual split tables, not train_indices.csv, test_indices.csv, or fold assignments.
        return new[] { "train", "test" }.Select(partition =>
        {
            ModelSelectionArtifactCacheEntry artifact = selection.Artifacts.Single(artifact =>
                string.Equals(artifact.ArtifactPath, $"{partition}.csv", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(artifact.ArtifactPath, $"{partition}.tsv", StringComparison.OrdinalIgnoreCase));
            return new SelectionArtifact(partition, artifact.ArtifactPath, artifact.BlobId);
        }).ToArray();
    }

    internal static IReadOnlyList<string> GetArtifactPaths(ParallelModelImputeResultResponseModel result)
    {
        // Impute result uses JSON extension data in the supplied test; do not assume a typed ArtifactFiles property.
        JsonElement root = JsonSerializer.SerializeToElement(result, result.GetType());
        return FindArtifactPaths(root).Distinct(StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<string> FindArtifactPaths(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if ((property.NameEquals("artifact_files") || property.NameEquals("ArtifactFiles")) &&
                    property.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement item in property.Value.EnumerateArray())
                        if (item.ValueKind == JsonValueKind.String && item.GetString() is string path &&
                            !string.IsNullOrWhiteSpace(path))
                            yield return path;
                }
                else
                    foreach (string path in FindArtifactPaths(property.Value))
                        yield return path;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (JsonElement item in element.EnumerateArray())
                foreach (string path in FindArtifactPaths(item))
                    yield return path;
    }
}
```

## Appendix G. Scope and known limitations

This document was derived from the supplied C# files, cache samples and ZIP archives. It proposes conditional conventions for future modules and labels illustrative JSON and code. No new SDK members are asserted to exist. The existing helpers and tests were not edited. No compilation or live API/worker testing was performed; full SDK project and future module contracts are required for that. The current separate-partition Impute behaviour, model-selection cache merge identity, fixed output root and instance-local throttle are preserved reference limitations, not silently corrected by this standard.
