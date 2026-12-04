# ParallelModel SDK — ML Pipeline Module

**Version:** 3.0 — finalised design and implementation specification  
**Target:** `ParallelModel.Sdk` / .NET 10  
**Namespace:** `ParallelModel.Sdk.ML.Pipeline`  
**Status:** Finalised design requirements; implementation, compilation and live validation pending.  
**Supersedes:** Versions 1.0, 1.1 and 2.0.
**Implementation order:** ModelSelection → Impute first; then optional transformations and terminal training.
**Date:** 3 December 2026.

## Contents

- [1. Purpose and boundaries](#1-purpose-and-boundaries)
- [2. Overall architecture](#2-overall-architecture)
- [3. Public API — declarative configuration](#3-public-api--declarative-configuration)
- [4. Modules, job contracts and supported algorithm scope](#4-modules-job-contracts-and-supported-algorithm-scope)
- [5. Input, artifact and output contracts](#5-input-artifact-and-output-contracts)
- [6. Shared remote job lifecycle](#6-shared-remote-job-lifecycle)
- [7. Automatic partition handover](#7-automatic-partition-handover)
- [8. Terminal training step and model extraction](#8-terminal-training-step-and-model-extraction)
- [9. Optional callbacks](#9-optional-callbacks)
- [10. Job, step and run results](#10-job-step-and-run-results)
- [11. Prediction — external to the pipeline](#11-prediction--external-to-the-pipeline)
- [12. Suggested SDK folder structure](#12-suggested-sdk-folder-structure)
- [13. Operational policy](#13-operational-policy)
- [14. Implementation milestones and acceptance tests](#14-implementation-milestones-and-acceptance-tests)
- [15. Implementation checklist and integration-test standard](#15-implementation-checklist-and-integration-test-standard)
- [16. Evidence, assumptions and limitations](#16-evidence-assumptions-and-limitations)

## 1. Purpose and boundaries

The pipeline is a client-side orchestration module that runs existing ML SDK operations in a caller-configured sequence. The caller provides a dataset that already exists in blob storage, configures algorithm settings, optionally attaches response observers, and runs the pipeline. The pipeline submits and monitors remote jobs, retrieves logs and results, extracts artifacts and automatically transfers their blob references to the next compatible step.

The complete training pipeline ends by extracting `model.joblib` and returning the extracted model blob ID. Prediction is an independent call using the existing `PredictClient` and that model reference. Dataset generation and uploading are independent calls before the pipeline. Neither Dataset nor Predict is a registered pipeline step. No new service-side pipeline endpoints are required for orchestration.

The default and final product contract is a **complete training pipeline**: exactly one ModelSelection step first, zero or more compatible optional transformations, and exactly one model-producing training step last. A preparation-only execution is an explicit development/integration-test mode for the initial ModelSelection → Impute implementation; it is not a valid complete training pipeline and cannot claim a model output. Multiple training runs can be configured as independent pipelines; branching and implicit multi-estimator training are out of scope.

### 1.1 Non-negotiable requirements

| ID | Requirement |
|---|---|
| R01 | Dataset upload/generation occurs before Create; only an existing dataset reference enters the pipeline. |
| R02 | Configure accepts a declarative ordered list of operations, not a sequence of Add methods. |
| R03 | ModelSelection is mandatory, first, and produces a usable train/test pair. |
| R04 | Impute, FeatureExtraction, Preprocessing, RandomProjection, FeatureSelection and Decomposition are optional; compatible operations may repeat. |
| R05 | Exactly one supported model-producing trainer is mandatory and terminal in training mode. |
| R06 | Every remote job executes Send → Status (all polls) → Logs → Result → Extract on the successful path. |
| R07 | Automatically route extracted blob IDs and actual schema from the immediately preceding step; no intermediate IDs from the caller. |
| R08 | Keep train/test identities separate. Preserve original responses for every job, regardless of callback registration. |
| R09 | All callback containers and individual handlers are optional, both at step and run scope. |
| R10 | Final output is the extracted direct model.joblib blob with its metadata, not the result ZIP. |
| R11 | Predict is external; pipeline never invokes it. |
| R12 | Do not depend on local downloads, re-uploads, integration-test caches, environment variables or xUnit. |
| R13 | Training must use verified train-fitted transformations on test, not independently fitted test transformations. |
| R14 | Reject incompatible or incomplete configurations and stop downstream execution on required output failure. |

### 1.2 Configuration grammar

```text
TrainingPipeline    := ModelSelection Transformation* Trainer
PreparationOnly     := ModelSelection Transformation*
Transformation      := Impute | FeatureExtraction | Preprocessing
                       | RandomProjection | FeatureSelection | Decomposition
Trainer             := Svm | Tree | NeuralNetwork | LinearModel | Ensemble
                       | NaiveBayes | Neighbors | GaussianProcess | KernelRidge | Isotonic
```

The grammar describes structural validity, not automatic algorithm compatibility or implementation availability. The default mode is Training; PreparationOnly must be explicitly selected and is restricted to development/diagnostic use. A transformation is never required merely because the module exists. An optional step can be necessary for a particular dataset or estimator (e.g. vectorizing text before a numerical SVM), in which case incompatible configurations are rejected rather than silently injecting the missing step. Dataset, Predict and unsupported modules are excluded in both modes.

## 2. Overall architecture

```mermaid
flowchart TD
    U[Upload dataset] --> D[Existing dataset blob and metadata]
    G[Generate dataset] --> D
    subgraph P[ML Pipeline]
        C[Create and Configure] --> S[ModelSelection]
        S --> I[Impute - optional]
        I --> F[FeatureExtraction - optional]
        F --> PP[Preprocessing - optional]
        PP --> R[RandomProjection - optional]
        R --> FS[FeatureSelection - optional]
        FS --> DE[Decomposition - optional]
        DE --> T[One terminal estimator: SVM / Tree / NN / LinearModel / etc.]
        T --> M[Extract model.joblib]
    end
    D --> C
    M --> X[PipelineRunResult: extracted model blob and schema]
    X --> PR[External PredictClient]
```

The arrows between partition-producing steps represent a pair of train and test artifacts, plus schema, provenance and encryption-key references. Optional steps are omitted from the configured list rather than executed as no-op remote jobs. The order shown is illustrative, not an instruction to apply every transformation to every dataset. FeatureExtraction applies to compatible text inputs; numerical data can bypass it. The SDK must reject incompatible adjacent contracts rather than silently reorder steps or select a different algorithm.

### 2.1 Mandatory versus optional modules

| Stage | Cardinality in training mode | Role |
|---|---|---|
| Dataset | External; one existing input | Upload or generate and obtain actual table blob |
| ModelSelection | Exactly 1, first | Split into train and test |
| Impute | 0 or more compatible occurrences | Missing-value handling |
| FeatureExtraction | 0 or more compatible occurrences | Feature construction from supported inputs |
| Preprocessing | 0 or more compatible occurrences | Scaling, normalization, encoding and other compatible operations |
| RandomProjection | 0 or more compatible occurrences | Dimensionality reduction |
| FeatureSelection | 0 or more compatible occurrences | Select features |
| Decomposition | 0 or more compatible occurrences | Optional compatible decomposition |
| Model training | Exactly 1, last | Train a model and extract model.joblib |
| Predict | External; zero or more calls | Infer using extracted standalone model |

Optional steps have no placeholders or implicit jobs. If RandomProjection is omitted between Preprocessing and FeatureSelection, the preprocessing output goes directly to feature selection. If every transformation is omitted, ModelSelection hands its pair directly to the trainer. The configuration order is the execution order, not a fixed list of stages.

## 3. Public API — declarative configuration

```csharp
using static ParallelModel.Sdk.ML.Pipeline.PipelineSteps;

var pipeline = client.PipelineClient.Create(input, options);

pipeline.Configure(
    ModelSelection(modelSelectionSettings),
    Impute(imputeSettings),
    FeatureExtraction(featureExtractionSettings),
    Preprocessing(preprocessingSettings),
    RandomProjection(randomProjectionSettings),
    FeatureSelection(featureSelectionSettings),
    Svm(svmSettings)
);

PipelineRunResult result = await pipeline.RunAsync();
```

`Create` initialises an isolated pipeline instance without remote calls. `Configure` accepts ordered step descriptors; `RunAsync` executes a frozen snapshot sequentially. It is not necessary to use `.Add...` methods. C# ordinary class instances are not callable; `Configure(params IPipelineStep[] steps)` supplies the desired function-like list of operations. The static factory methods are proposed SDK methods, not existing SDK methods.

```csharp
public sealed class ParallelModelPipelineClient
{
    public ParallelModelPipeline Create(PipelineInput input, PipelineOptions options);
}

public sealed class ParallelModelPipeline
{
    public ParallelModelPipeline Configure(params IPipelineStep[] steps);
    public Task<PipelineRunResult> RunAsync(
        PipelineCallbacks? callbacks = null,
        CancellationToken cancellationToken = default);
}
```

Example factories (signature pattern, not compilable implementation):

```csharp
public static class PipelineSteps
{
    public static IPipelineStep ModelSelection(ModelSelectionSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep Impute(ImputeSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep FeatureExtraction(FeatureExtractionSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep Preprocessing(PreprocessingSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep RandomProjection(RandomProjectionSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep FeatureSelection(FeatureSelectionSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep Decomposition(DecompositionSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep Svm(SvmSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep Tree(TreeSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep NeuralNetwork(NeuralNetworkSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep LinearModel(LinearModelSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep Ensemble(EnsembleSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep NaiveBayes(NaiveBayesSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep Neighbors(NeighborsSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep GaussianProcess(GaussianProcessSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep KernelRidge(KernelRidgeSettings settings, PipelineCallbacks? callbacks = null);
    public static IPipelineStep Isotonic(IsotonicSettings settings, PipelineCallbacks? callbacks = null);
}
```

Each settings family uses algorithm-specific settings types rather than a single untyped parameter dictionary. They must not expose required intermediate blob IDs. The adapters construct fresh concrete SDK request DTOs with init-only IDs bound from the current pipeline input. Optional advanced typed request factories can receive the resolved inputs; their output must be checked for conflicting IDs and schema. Preserve the concrete generic request type through `SendAsync<TRequest>`; do not serialise an empty marker interface instead of the request.

### 3.1 Alternative configurations

```csharp
// Numerical classification
pipeline.Configure(
    ModelSelection(splitSettings),
    Impute(numericalImputeSettings),
    Preprocessing(scalerSettings),
    FeatureSelection(selectorSettings),
    Tree(treeSettings)
);

// Text classification (requires verified shared vocabulary/label alignment)
pipeline.Configure(
    ModelSelection(splitSettings),
    Impute(textImputeSettings),
    FeatureExtraction(tfidfSettings),
    FeatureSelection(textSelectorSettings),
    LinearModel(logisticRegressionSettings)
);

// Neural network: use a compatible numerical feature matrix
pipeline.Configure(
    ModelSelection(splitSettings),
    Impute(numericalImputeSettings),
    Preprocessing(scalerSettings),
    NeuralNetwork(mlpSettings)
);

// Minimum complete training pipeline: no optional transformations or callbacks
pipeline.Configure(ModelSelection(splitSettings), Svm(svmSettings));

// Omit RandomProjection, FeatureExtraction, FeatureSelection and Decomposition
pipeline.Configure(ModelSelection(splitSettings), Impute(numericalImputeSettings),
    Preprocessing(scalerSettings), Tree(treeSettings));

// Initial development milestone: create a separate explicitly preparation-only pipeline
var preparation = client.PipelineClient.Create(input, preparationOptions);
preparation.Configure(ModelSelection(splitSettings), Impute(numericalImputeSettings));
var preparationResult = await preparation.RunAsync();
```

Here `preparationOptions.Mode` must be `PipelineMode.PreparationOnly`; the default training options reject the final two-step preparation configuration. These are configuration sketches. Each settings variable represents algorithm-specific SDK settings to implement, not a variable supplied by the existing SDK. A configuration succeeds only for supported adapter/output contracts. A successful preparation-only run cannot be used directly for Predict.

### 3.2 Execution modes and options

```csharp
public enum PipelineMode { Training, PreparationOnly }

public sealed class PipelineOptions
{
    public PipelineMode Mode { get; init; } = PipelineMode.Training;
    public required string ComputeSize { get; init; }
    public required Func<string, string> ResolveEncryptionKey { get; init; }
    public required string DefaultOutputKeyReference { get; init; }
    public IReadOnlyDictionary<string, string>? StepOutputKeyReferences { get; init; }
    public TimeSpan ApiTimeout { get; init; } = TimeSpan.FromSeconds(300);
    public TimeSpan PollingInterval { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan StatusTimeout { get; init; } = TimeSpan.FromMinutes(10);
    public TimeSpan LogTimeout { get; init; } = TimeSpan.FromMinutes(5);
    public TimeSpan ResultTimeout { get; init; } = TimeSpan.FromMinutes(5);
    public TimeSpan ExtractTimeout { get; init; } = TimeSpan.FromMinutes(5);
    public TimeSpan? OverallTimeout { get; init; }
    public TimeSpan MinSendInterval { get; init; } = TimeSpan.FromSeconds(12);
    public int LogMaxAttempts { get; init; } = 10;
    public int ExtractMaxAttempts { get; init; } = 5;
    public bool AllowIndependentPartitionFitForDiagnostics { get; init; } = false;
}
```

These options are proposed; defaults follow integration tests where possible. Key overrides are indexed by unique step name; missing overrides use the default reference. The SDK assigns stable unique step names from the index and module (e.g. `02-Impute`), optionally accepting a caller name. The compute setting can be overridden in an individual step descriptor. The independent-fit switch is legal only in PreparationOnly mode; it cannot weaken the Training correctness gate. No optional transformation is enabled by default. Passing no callbacks is always legal.

### 3.3 Internal configuration contract

```csharp
public enum PipelineStepKind { Selection, Transformation, Training }

public interface IPipelineStep
{
    string Module { get; }
    string Algorithm { get; }
    PipelineStepKind Kind { get; }
    PipelineCallbacks? Callbacks { get; }
}
```

Factories create immutable descriptors; the internal adapter registry maps `(module, algorithm)` to the existing client, concrete request builder, accepted input/output type and supported fit/transform contract. The interface is a descriptor, not a promise that arbitrary third-party steps can execute. `Configure` replaces the entire ordered list; it does not append. Store a defensive snapshot of the configuration and settings, never mutable global step state. A new RunAsync on the same configured instance obtains a new run ID and builds fresh requests. Concurrent runs or Configure during a run are rejected. Create and Configure do not submit remote jobs.

### 3.4 Configuration validation

Before the first Send, check the list is nonempty, all entries are non-null and registered, exactly one selection exists at index zero, all middle entries are transformations, and the final entry is exactly one training step in Training mode. PreparationOnly rejects any trainer. Validate the existing dataset ID, schema, format, target for the chosen split/estimator, key references, positive timeouts and algorithm settings. Validate the declared adjacent data-kind and artifact contracts, including fitted-state capability. At runtime validate the actual resolved outputs before the next Send. Do not pre-submit independent jobs or hide a configuration error by automatically replacing algorithms.

| Configuration | Training | PreparationOnly |
|---|---|---|
| ModelSelection → Svm | Valid structure | Rejected |
| ModelSelection → Impute → Tree | Valid structure; requires fit reuse | Rejected |
| ModelSelection → Impute | Rejected (no trainer) | Valid structure |
| ModelSelection | Rejected (no trainer) | Valid structure |
| Impute → Tree | Rejected (no selection) | Rejected |
| ModelSelection → Tree → Svm | Rejected (two trainers) | Rejected |
| ModelSelection → Tree → Preprocessing | Rejected (trainer not terminal) | Rejected |
| ModelSelection → RandomProjection → Tree | Valid structure if compatible | Rejected |
| ModelSelection → Dataset/Predict | Rejected (external operations) | Rejected |

“Valid structure” is not a guarantee of worker availability or compatible schemas. Fail before submitting any jobs for unsupported adapter capabilities known at configuration time. Once runtime output becomes available, repeat only the necessary operational compatibility checks. No integration-test assertions or file-content checking are part of routine orchestration.

### 3.5 Example settings-only caller workflow

The following is the intended final public API shape. All `Pipeline*Settings` types are proposed new settings DTOs, not existing SDK classes. They contain algorithm parameters and compatible output options, without intermediate IDs. For illustration, the first three concrete types specialise `ModelSelectionSettings`, `ImputeSettings` and `TreeSettings`, respectively. The adapter registry maps these types to TrainTestSplit, SimpleImputer and DecisionTreeClassifier request builders.

```csharp
using ParallelModel.Sdk.ML.Pipeline;
using static ParallelModel.Sdk.ML.Pipeline.PipelineSteps;

// Existing client, modelId, datasetBlobId, features, target and key are caller-owned.
var input = new PipelineInput(modelId, new PipelineDatasetReference(
    datasetBlobId, "csv", PipelineDataKind.Numeric,
    features, target, "dataset-key"));

var options = new PipelineOptions
{
    ComputeSize = computeSize,
    DefaultOutputKeyReference = "dataset-key",
    ResolveEncryptionKey = reference => reference == "dataset-key"
        ? encryptionKey : throw new InvalidOperationException("Unknown key")
};

var pipeline = client.PipelineClient.Create(input, options);
pipeline.Configure(
    ModelSelection(new PipelineTrainTestSplitSettings
    {
        TestSize = 0.2, RandomState = 42, Shuffle = true, Stratify = true
    }),
    Tree(new PipelineDecisionTreeClassifierSettings
    {
        RandomState = 42, MaxDepth = 5
    })
);
var result = await pipeline.RunAsync();
if (result.Status == PipelineExecutionStatus.Succeeded && result.Model is { } model)
    Console.WriteLine(model.ModelBlobId);
```

For a compatible training chain with verified fitted-state support, insert `Impute(new PipelineSimpleImputerSettings { Strategy = "mean" })` before Tree. For the initial diagnostic implementation only, use a fresh `PipelineOptions` with `Mode = PipelineMode.PreparationOnly` and the explicit diagnostic opt-in when needed, and configure only ModelSelection and Impute. The caller never populates the train/test blob IDs. The SDK creates each request with the latest upstream extracted references. All examples assume a labelled numeric classification dataset; regression settings should use a compatible regressor and non-stratified split. This is a design usage example, not currently compilable against the unmodified SDK.

## 4. Modules, job contracts and supported algorithm scope

The supplied SDK archive contains all clients below. Their job methods are `SendAsync`, `StatusAsync`, `LogAsync`, `ResultAsync`, and `ExtractAsync`. Their response shapes differ. The pipeline adapters must not assume every response is a typed DTO.

| Module | Example algorithms / scope | Input contract inspected | Chain output | Existing response style |
|---|---|---|---|---|
| ModelSelection | TrainTestSplit initially | Single `InputBlobId` | Train/test pair | Typed DTOs |
| Impute | SimpleImputer, KNNImputer, IterativeImputer; MissingIndicator only if suitable | Single `InputBlobId` | Imputed pair | Typed DTOs |
| FeatureExtraction | CountVectorizer, TfidfVectorizer, HashingVectorizer, TfidfTransformer where compatible | Single `InputBlobId` (CountVectorizer inspected) | Feature matrix pair + labels/schema | JsonElement |
| Preprocessing | StandardScaler, Normalize, QuantileTransformer, OneHotEncoder | Single `InputBlobId` (StandardScaler inspected) | Transformed pair | Typed DTOs |
| RandomProjection | GaussianRandomProjection, SparseRandomProjection | Single `InputBlobId` | Projected pair | JsonElement |
| FeatureSelection | SelectKBest, VarianceThreshold, other compatible selectors | Single `InputBlobId` (SelectKBest inspected) | Selected pair | Typed DTOs |
| Decomposition | PCA, TruncatedSVD or other verified variants | Single `InputBlobId` (PCA inspected; text/vectorizer-specific) | Decomposed pair with aligned labels/schema | JsonElement |
| Svm | SVC, LinearSVC, LinearSVR and compatible estimators | `TrainBlobId` + `TestBlobId` (SVC inspected) | Model reference | JsonElement |
| Tree | DecisionTreeClassifier/Regressor, ExtraTreeClassifier/Regressor | Train + test | Model reference | JsonElement |
| NeuralNetwork | MLPClassifier, MLPRegressor | Train + test | Model reference | JsonElement |
| LinearModel | LogisticRegression, SGDClassifier, RidgeClassifier | Train + test (LogisticRegression inspected) | Model reference | JsonElement |
| Ensemble | Random forest / boosting / bagging estimators where supported | Verify concrete request | Model reference | JsonElement |
| NaiveBayes | GaussianNB, BernoulliNB, MultinomialNB, CategoricalNB, ComplementNB | Verify concrete request | Model reference | JsonElement |
| Neighbors | KNeighborsClassifier/Regressor and compatible estimators | Verify concrete request | Model reference | JsonElement |
| GaussianProcess | GaussianProcessClassifier/Regressor | Verify concrete request | Model reference | JsonElement |
| KernelRidge | KernelRidge | Verify concrete request | Model reference | JsonElement |
| Isotonic | IsotonicRegression | Verify concrete request and feature restrictions | Model reference | JsonElement |

The table is a proposed adapter coverage plan, not evidence that every algorithm produces an inference-compatible model. Non-estimator operations (e.g. `l1_min_c`, parameter grids, diagnostics) cannot be terminal trainers. BernoulliRBM and other transformers are not automatically supervised terminal estimators. Decomposition is optional and must use the actual input contract: the supplied PCA DTO takes a text column and vectorizer parameters, so it is not a generic numerical matrix PCA adapter. Cluster is not included in the final required scope; a future addition requires algorithm-specific fit/predict semantics and model-artifact verification.

## 5. Input, artifact and output contracts

```csharp
public enum PipelinePartition { Dataset, Train, Test, Both }
public enum PipelineDataKind { Text, Numeric, Categorical, Mixed }

public sealed record PipelineDatasetReference(
    Guid BlobId,
    string FileFormat,
    PipelineDataKind DataKind,
    IReadOnlyList<string> FeatureColumns,
    string? TargetColumn,
    string EncryptionKeyReference);

public sealed record PipelineInput(Guid ModelId, PipelineDatasetReference Dataset);

public sealed record PipelineArtifactReference(
    Guid BlobId,
    string ArtifactPath,
    string FileFormat,
    PipelineDataKind DataKind,
    IReadOnlyList<string> FeatureColumns,
    string? TargetColumn,
    string EncryptionKeyReference,
    Guid SourceJobId,
    PipelinePartition Partition);

public sealed record PipelinePartitionSet(
    PipelineArtifactReference Train,
    PipelineArtifactReference Test);

public sealed record PipelineExtractedArtifact(
    Guid BlobId,
    string ArtifactPath,
    string Role,
    string EncryptionKeyReference,
    Guid SourceJobId,
    PipelinePartition Partition);

public sealed record PipelineModelReference(
    Guid ModelBlobId,
    string ArtifactPath,
    string Module,
    string Algorithm,
    Guid TrainingJobId,
    IReadOnlyList<string> FeatureColumns,
    PipelineDataKind DataKind,
    string? TargetColumn,
    string EncryptionKeyReference,
    IReadOnlyList<PipelineExtractedArtifact> TransformationArtifacts,
    bool AcceptsRawInput);
```

Preserve the feature order, data type, file format, target alignment and source-job identity. When a step changes the feature schema, the adapter must get the actual new schema from verified worker metadata or a deterministic output contract. Never reuse the original feature list after a schema-changing transformation merely because it was available. If schema or target alignment is unknown, stop before a dependent step. Schema inspection/download is not a normal transfer mechanism; do not require local CSV files or cache files. If metadata is insufficient, extend the worker contract rather than guessing.

Use a discriminated internal output contract (dataset, partition pair, trained model) and enforce the accepted input/output kinds before and during execution. Keep all historical step outputs, not only the most recent pair. The model reference records the exact final training feature order and transformation provenance. Key references are opaque; raw secrets must not be stored in result histories or exposed in callback context.

### 5.1 Dataflow state and provenance

A run starts with exactly one external dataset reference. Each step consumes a frozen snapshot of the previous output. A pair contains one authoritative train reference and one authoritative test reference, with their source job IDs and key references. A schema-changing step publishes a new pair only after resolving both outputs. A trainer consumes the final pair and publishes the terminal model. Store lineage for each output: run ID, step index, input blob IDs, source partition, source job ID, original artifact path, extracted blob ID and optional fitted-state identity. The model output additionally records the module, algorithm, feature order, compatible inference modes if verified, and preprocessing provenance. Do not include the target as a feature; do not promote metadata columns such as row index or partition to predictors.

Fitted-state artifacts and auxiliary metrics are not necessarily tables. Use `PipelineExtractedArtifact` for generic extracted artifacts, including auxiliary files and model/transformer state; table-specific schema belongs only on dataset/partition references. The model reference includes a generic artifact manifest of verified fitted transformations. Store the exact worker-produced schema, including sparse/dense layout and feature order when relevant.

## 6. Shared remote job lifecycle

Every registered step uses existing module clients. A shared job executor handles lifecycle, polling and observation; module adapters handle concrete requests, response interpretation and artifact selection.

```mermaid
flowchart TD
    S[SendAsync] --> P[StatusAsync]
    P --> Q{Job state}
    Q -->|Pending or running| W[Wait polling interval]
    W --> P
    Q -->|Failed or cancelled| E[Best-effort logs and partial result]
    Q -->|Succeeded| L[LogAsync]
    L --> R[ResultAsync]
    R --> X[ExtractAsync for each artifact]
    X --> A[Resolve chain-ready output]
    A --> N[Return to pipeline orchestrator]
```

1. Construct a concrete request from the current in-memory input and step settings; obtain encryption keys and a send throttle slot.
2. Call SendAsync once by default. Record the original response and obtain the returned job ID. Never confuse model resource ID, job ID, source archive ID, and extracted blob ID.
3. Poll StatusAsync until a successful terminal state, explicit failure, timeout or cancellation. Retain every actual response, including terminal error statuses. Each call triggers its optional observer.
4. Retrieve logs after success; on job failure attempt logs with a bounded policy if cancellation permits. Transient logs unavailability may be recorded as a warning rather than preventing usable output.
5. Retrieve result with a bounded retry policy. Parse the module's documented artifact list, including the Impute extension-data getter where applicable.
6. Extract each declared artifact, preserving the exact path and returned original response. Resolve the required output artifact from `UploadedBlobId` or the corresponding verified JSON field. Do not use source/archive blob IDs for downstream jobs.
7. Publish a chain-ready step output only after required artifacts and metadata for every required partition are available. Invoke optional completion observers and advance automatically.

SDK DTO modules should use their typed response fields. JsonElement modules must use explicit module parsers for actual job ID, status, artifact list and uploaded blob fields; preserve the original JSON response as received. No fake typed projection should replace it in observer events. Do not treat an unrecognised state as success. Optional download or persistence remains the caller's responsibility.

### 6.1 Orchestrator algorithm (implementation pseudocode)

```text
RunAsync(globalCallbacks, cancellationToken):
    snapshot and validate configuration and options
    allocate runId, linked cancellation/deadline and response sequence
    current = Dataset(input.Dataset)
    history = []
    for step in configured order:
        create step history before any remote call
        check cancellation and actual input compatibility
        adapter = resolve(module, algorithm)
        execute adapter against current input using shared executor
        shared executor retains every response before invoking observers
        verify chain-ready output (dataset pair or model)
        commit completed step and immutable output
        invoke optional step-completed callbacks
        current = completed step output
    if Training: require a terminal model with verified chain semantics
    if PreparationOnly: require partition pair; model is null
    return successful run result with history
on runtime failure/cancellation:
    retain active step/job partial history and previous completed steps
    return failed/cancelled run result; do not publish final success output
finally:
    release per-instance execution guard and dispose linked token source
```

Argument/configuration errors before the run starts may throw `ArgumentException` or a dedicated pipeline configuration exception; runtime execution failures are represented in `PipelineRunResult`. Cancellation returns `Cancelled` with partial history, including when a callback observes cancellation. A public API choosing to throw on runtime failures instead must expose the same partial result through a documented exception contract; do not mix the two behaviours arbitrarily. The design in this specification selects the result-returning runtime contract.

### 6.2 Adapter responsibilities

The shared executor never guesses artifact names or interprets arbitrary response JSON. Each registered adapter provides a concrete request factory, module-specific SDK delegates for the five operations, job ID and status readers, result artifact-list reader, extract blob reader, output-role resolver, and input/output schema contract. Each remote job is identified by `(runId, stepIndex, jobId, partition)` and records its input references. A transformation adapter can plan either a verified single paired job, verified train-fit plus test-transform jobs, or a diagnostic independent-job pair in explicit preparation mode. Keep this planning separate from the executor. Build typed request DTOs at send time with resolved input IDs and keys, not at Configure time.

## 7. Automatic partition handover

### 7.1 ModelSelection

One job consumes the external dataset. Initially support TrainTestSplit only for chaining. Resolve exactly one train and one test artifact from the verified result paths; the supplied helper recognises `{partition}.csv` suffixes. Extract each and build a `PipelinePartitionSet`. Other model-selection operations may produce folds, scores or parameter grids, not a unique pair, and require dedicated output contracts before enabling chaining.

### 7.2 Single-input transformations

Impute, FeatureExtraction, Preprocessing, RandomProjection, FeatureSelection and Decomposition currently have single-input request variants. A partition-preserving adapter receives the pair and performs the necessary train and test lifecycles, with distinct job IDs where two remote jobs are required. It owns the association between each extracted output and its partition.

```text
previous.Train.BlobId -> train request.InputBlobId -> train extraction -> next.Train.BlobId
previous.Test.BlobId  -> test request.InputBlobId  -> test extraction  -> next.Test.BlobId
```

The following logical output roles are mandatory; filenames are not universal and must be verified against real module results:

| Step | Required artifact role | Filename evidence / rule |
|---|---|---|
| Impute | Imputed dataset, with target preserved | `imputed.csv` referenced by preprocessing helper |
| FeatureExtraction | Vectorized feature matrix, label mapping and vocabulary/schema | Exact worker artifact names and dense/sparse format require verification |
| Preprocessing | Transformed dataset | `transformed.csv` referenced by downstream helpers |
| RandomProjection | Projected feature matrix | Verify actual result artifact path and schema; do not assume input helper path is output |
| FeatureSelection | Selected feature matrix and selected feature ordering | Verify actual selected dataset path and target preservation |
| Decomposition | Decomposed feature matrix and mapping | Verify actual output path, label preservation and fitted basis |

Extract auxiliary artifacts and retain them in job history, but route only the explicitly designated chain-ready artifact. Do not select the first CSV, a graph, diagnostics, a missingness report, a vocabulary file or an archive as a dataset. Reject absent or ambiguous required artifacts. Do not run test data through the training partition by accident. No user callback, test cache, manual intermediate IDs or download/re-upload round trip is required.

### 7.3 Critical statistical correctness gate

A single-input API does **not** by itself demonstrate support for applying a fitted train transformation to test data. Independently fitting imputers, scalers, encoders, vocabulary/IDF, projection matrices or selectors on test data is unsafe for a valid held-out training evaluation; equal random seeds or equal column counts do not prove the same feature mapping.

Production training mode must fit on train only, retain the fitted transformation or deterministic mapping, and apply that exact state to test. A worker may do this with one paired-input job or two jobs with a verified fit/transform contract. The supplied SDK does not establish such a contract across the requested transformations. Therefore implement the first preparation milestone using its existing independent-job contract only as an explicitly labelled compatibility/diagnostic mode. Mark that result as not evaluation-ready. Block terminal training from unverified independently fitted transformations in production mode. Do not market an independently fitted test pipeline as a statistically valid evaluation. Worker/API extensions are prerequisites where the current contracts cannot guarantee reuse.

Stateless transformations may be allowed when their exact mapping and schema preservation are established; HashingVectorizer, for example, needs identical settings and deterministic feature mapping, but still requires verification of row/target alignment. Supervised feature selection must never fit using held-out test labels. Avoid internal re-splitting of the external train/test sets; verify worker evaluation settings. MissingIndicator may output indicators rather than imputed features, so support it only with a suitable downstream contract.

### 7.4 Automatic handover with skipped optional stages

```text
Configured: ModelSelection → Impute → Preprocessing → Tree

D0                       external dataset blob
S.train / S.test         ModelSelection Extract responses
I.train / I.test         Impute Extract responses, inputs S.train / S.test
P.train / P.test         Preprocessing Extract responses, inputs I.train / I.test
M                        Tree model Extract response, inputs P.train / P.test
```

Each symbol represents the actual extracted blob ID plus its metadata, not a file path alone. There are no calls to FeatureExtraction, RandomProjection, FeatureSelection or Decomposition. In the minimum configuration `ModelSelection → Tree`, the trainer receives `S.train` and `S.test` directly. Never use an older cached artifact because an optional step was skipped. The step index and module alone are not an artifact lookup key; use the current run's returned references and explicit artifact role.

### 7.5 First milestone: concrete request binding

The following code illustrates internal adapter construction using the existing ModelSelection and Impute DTOs. These are not new public request models. The caller supplies only the original dataset and algorithm settings. `output` is the existing appropriate module output DTO constructed by the adapter, with a unique output name and normal record metadata.

```csharp
// Inside TrainTestSplit adapter; dataset is the pipeline's external reference.
var splitRequest = new TrainTestSplitJobSendRequestModel
{
    Input = new TrainTestSplitJobSendRequestModel.TrainTestSplitInputModel
    {
        InputBlobId = dataset.BlobId,
        FeatureColumns = dataset.FeatureColumns.ToList(),
        TargetColumn = dataset.TargetColumn!,
        FileFormat = dataset.FileFormat,
        AlgorithmType = "train_test_split",
        AlgorithmParams = new()
        {
            TestSize = 0.2, RandomState = 42, Shuffle = true, Stratify = isClassification
        },
        Evaluation = new()
        {
            TestSize = 0.2, RandomState = 42, Shuffle = true, Stratify = isClassification
        },
        GenerateGraphs = false
    },
    Output = selectionOutput,
    RequestTimeoutSeconds = 300
};

// Inside SimpleImputer adapter, for each resolved partition in diagnostic mode.
var imputeRequest = new SimpleImputerJobSendRequestModel
{
    Input = new SimpleImputerJobSendRequestModel.SimpleImputerInputModel
    {
        InputBlobId = partition.BlobId,
        FeatureColumns = partition.FeatureColumns.ToList(),
        TargetColumn = partition.TargetColumn!,
        FileFormat = partition.FileFormat,
        ClassifierType = "SimpleImputer",
        ClassifierParams = new()
        {
            Strategy = isText ? "most_frequent" : "mean",
            AddIndicator = false, KeepEmptyFeatures = true
        },
        DataType = isText ? "categorical" : "numeric",
        MissingTokens = new() { "", "NA", "NaN", "nan", "null", "?" },
        KeepOtherColumns = true,
        Evaluation = new() { TestSize = 0.2, RandomState = 42, Shuffle = true },
        GenerateGraphs = false
    },
    Output = imputeOutput,
    RequestTimeoutSeconds = 300
};
```

These values mirror the supplied test request patterns, not universal defaults for all datasets. The evaluation field is shown to satisfy the current DTO, not as permission to re-split held-out data. Its worker semantics require verification. Production fit/transform binding needs the verified contract described above. For numeric and text modes use explicit settings rather than inferring from the dataset name. Submit the concrete DTO directly through `client.ModelSelectionClient.SendAsync` or `client.ImputeClient.SendAsync`, using the resolved keys and compute options.

## 8. Terminal training step and model extraction

SVM, Tree, NeuralNetwork, LinearModel and other approved estimators consume the most recent compatible partition pair, not the original dataset. For inspected paired-input requests, build the concrete request once:

```csharp
// Internal adapter: request binding sketch
TrainBlobId = partitions.Train.BlobId;
TestBlobId  = partitions.Test.BlobId;
// FeatureColumns comes from the final verified shared ordered schema.
```

Training is a single paired job for the inspected SVC, DecisionTreeClassifier, MLPClassifier and LogisticRegression requests. Other algorithms must be checked individually. Train and test input keys are resolved separately. Require compatible ordered features, target and file format; no silently intersecting columns or refitting feature transforms on test. Fit the estimator on train, evaluate on test according to the verified worker contract. Verify model-producing algorithms and prediction capabilities before enabling them.

The trainer runs the same Send → Status → Logs → Result → Extract lifecycle. Extract the model artifact as a standalone blob. The supplied `ML.PredictHelper.cs` resolves `model/model.joblib` from cached training artifacts. Use that verified role/path where returned, or another explicitly supported path declared by the module adapter. Require exactly one intended model file. Store its extract response and return the extracted blob ID as `PipelineModelReference.ModelBlobId` (not the archive ID). Keep the remaining metrics, graphs and other artifacts separately. A missing model, ambiguous model, failed extraction or unsupported non-estimator operation prevents a successful model-producing result.

No later pipeline step consumes a terminal model in this version. Prediction stays outside the pipeline. Training modules are alternatives, not a mandatory SVM → Tree → NN → LinearModel sequence.

## 9. Optional callbacks

All callback containers and all individual handlers are optional. They observe original SDK response objects, not data-transfer mechanisms. The same lifecycle runs with no callbacks, and all responses are retained. There is no callback required to supply the next blob or start the next step.

```csharp
public enum PipelineOperation { Send, Status, Logs, Result, Extract }

public sealed record PipelineResponseEvent(
    Guid RunId, int StepIndex, string StepName, string Module,
    string Algorithm, PipelinePartition Partition, Guid ModelId,
    Guid? JobId, PipelineOperation Operation, long Sequence,
    int Attempt, int? PollNumber, string? ArtifactPath,
    DateTimeOffset ReceivedAt, object Response);

public delegate Task PipelineResponseHandler(
    PipelineResponseEvent response, CancellationToken cancellationToken);

public sealed class PipelineCallbacks
{
    public PipelineResponseHandler? OnResponse { get; init; }
    public PipelineResponseHandler? OnSend { get; init; }
    public PipelineResponseHandler? OnStatus { get; init; }
    public PipelineResponseHandler? OnLogs { get; init; }
    public PipelineResponseHandler? OnResult { get; init; }
    public PipelineResponseHandler? OnExtract { get; init; }
    public Func<PipelineStepResult, CancellationToken, Task>? OnStepCompleted { get; init; }
    public Func<PipelineFailure, CancellationToken, Task>? OnError { get; init; }
}
```

Example:

```csharp
pipeline.Configure(
    ModelSelection(splitSettings),
    Impute(imputeSettings, callbacks: new PipelineCallbacks
    {
        OnStatus = ObserveImputeStatusAsync
    }),
    Preprocessing(scalerSettings),
    Tree(treeSettings, callbacks: new PipelineCallbacks
    {
        OnExtract = ObserveTreeExtractAsync
    })
);

var result = await pipeline.RunAsync(); // global callbacks also optional
```

A global handler sees every job; a step handler sees only its configured step. A two-job transform invokes its callbacks independently for Train and Test, with different job IDs. A paired training job is identified as Both, not falsely duplicated as two jobs. ModelSelection is Dataset for send/status/logs/result, and extraction can identify train/test roles. Model artifact extraction is tagged as Both for the paired training job, with artifact path identifying the model.

Record the original response before dispatch. Dispatch global OnResponse, global operation handler, local OnResponse, local operation handler, in order; skip null handlers. Await each supplied callback. A caller may filter by partition, operation, module or path. Keep every polling response, every logs batch and every extract response. Exceptions without a response are error events, not fabricated DTOs. Callback exceptions follow an explicit fail-fast default and preserve partial history; optionally support an observer-isolation policy later. Never let handlers mutate routing state or substitute extracted IDs. OnStepCompleted runs after the complete step output is ready and before the next step starts.

### 9.1 Original response access and persistence

A named method, lambda or async method can be supplied as a handler. This example uses actual supplied SDK response DTOs; JSON-returning modules retain their `JsonElement` response. The handler reads responses but does not control the orchestration.

```csharp
static Task ObserveAsync(PipelineResponseEvent e, CancellationToken ct)
{
    ct.ThrowIfCancellationRequested();
    switch (e.Response)
    {
        case ParallelModelModelSelectionSendResponseModel send:
            Console.WriteLine($"Selection job: {send.JobId}");
            break;
        case ParallelModelImputeSendResponseModel send:
            Console.WriteLine($"Impute {e.Partition}: {send.JobId}");
            break;
        case ParallelModelModelSelectionStatusResponseModel.Success status:
            Console.WriteLine($"Selection status: {status.Status}");
            break;
        case ParallelModelImputeStatusResponseModel.Success status:
            Console.WriteLine($"Impute {e.Partition}: {status.Status}");
            break;
        case ParallelModelModelSelectionExtractResponseModel extract:
            Console.WriteLine($"{e.ArtifactPath}: {extract.UploadedBlobId}");
            break;
        case ParallelModelImputeExtractResponseModel extract:
            Console.WriteLine($"{e.Partition}/{e.ArtifactPath}: {extract.UploadedBlobId}");
            break;
        case JsonElement json:
            Console.WriteLine($"{e.Module}/{e.Operation}: {json.ValueKind}");
            break;
    }
    return Task.CompletedTask;
}
```

The callback can optionally persist every response using its runtime type. File persistence belongs in application/test code; no SDK dependency on SharedResponseHelper. For example, use a caller-defined `SaveResponseAsync(event, token)` as OnResponse. For a file convention use `outputs/pipeline/<runId>/<stepIndex>-<module>/<partition>/<sequence>-<operation>.json`. Save the original SDK payload, not a replacement cache model. The SDK DTO is the original SDK response but not necessarily byte-identical to raw HTTP JSON after deserialization. Do not dump unreviewed sensitive contents into logs.

### 9.2 Callback ordering and partition examples

| Job / operation | Partition context | Notes |
|---|---|---|
| ModelSelection Send/Status/Logs/Result | Dataset | One selection job |
| ModelSelection Extract train.csv | Train | Same selection job ID |
| ModelSelection Extract test.csv | Test | Same selection job ID |
| Impute train lifecycle | Train | Train job ID and train input |
| Impute test lifecycle | Test | Test job ID and test input |
| Paired transformation or trainer lifecycle | Both | Single job for both partitions |
| Training model extraction | Both | Model role and exact artifact path |

Each step has independent local callback registration; repeated modules have separate descriptors. Global and local handlers are additive. A local `OnStatus` never receives another step's statuses. For extraction of auxiliary artifacts with no partition-specific role, retain the job scope. A callback receives the original response plus contextual metadata; protect internal routing by resolving required fields before invoking untrusted application observers and retaining immutable routing snapshots. If response DTOs are mutable, provide a defensive snapshot for observation or document read-only use and protect internal data independently. Never let a callback change the next blob ID. The same job lifecycle and routing run when all callbacks are null. OnError observes failures (including retryable ones) with `WillRetry`; errors in error-observers must not replace the original failure. Log-unavailability warnings are retained independently of callback presence.

## 10. Job, step and run results

```csharp
public enum PipelineExecutionStatus { Succeeded, Failed, Cancelled }

public sealed record PipelineFailure(
    Guid RunId, int StepIndex, string Module, PipelinePartition Partition,
    PipelineOperation? Operation, Guid? JobId, int Attempt,
    bool WillRetry, Exception Exception);

public sealed record PipelineJobResult(
    Guid? JobId, PipelinePartition Partition,
    IReadOnlyList<Guid> InputBlobIds, PipelineExecutionStatus Status,
    IReadOnlyList<PipelineResponseEvent> Responses,
    IReadOnlyList<PipelineExtractedArtifact> Artifacts,
    IReadOnlyList<PipelineFailure> Failures);

public sealed record PipelineStepResult(
    int Index, string Name, string Module, string Algorithm,
    PipelineExecutionStatus Status,
    IReadOnlyList<PipelineJobResult> Jobs,
    PipelinePartitionSet? Partitions,
    PipelineModelReference? Model,
    bool EvaluationReady);

public sealed record PipelineRunResult(
    Guid RunId, Guid ModelId, PipelineDatasetReference Input,
    PipelineExecutionStatus Status, IReadOnlyList<PipelineStepResult> Steps,
    PipelinePartitionSet? FinalPartitions, PipelineModelReference? Model,
    bool EvaluationReady, PipelineFailure? Failure);
```

A successful explicitly preparation-only run returns `FinalPartitions` and null Model. A normal training run without a trainer must fail configuration validation, not silently downgrade to preparation mode. A successful training run returns `Model` and retains the exact final training pair as `FinalPartitions`. A failed/cancelled run does not expose a final success output; previous completed steps and partial artifacts remain in `Steps`. Expose accessors for the original Send response, ordered statuses, logs batches, result and extracts. Preserve actual typed DTOs or `JsonElement` objects. All result lists are immutable snapshots. The proposed records are local orchestration contracts, not replacement service response models. Production mode must not report EvaluationReady if any upstream operation has unverified train/test transformation semantics.

### 10.1 Run result invariants

| Runtime outcome | Status | FinalPartitions | Model | History |
|---|---|---|---|---|
| Complete training success | Succeeded | Exact pair consumed by trainer | Required non-null | All steps/jobs |
| Explicit preparation success | Succeeded | Required non-null | Null | All preparation steps/jobs |
| Required operation or artifact fails | Failed | Null as final success output | Null | Completed and partial steps |
| Cancellation | Cancelled | Null as final success output | Null | Completed and partial steps |

`EvaluationReady` is a conservative property: true only for a verified complete training chain; false for a diagnostic preparation run and any failed/cancelled run. Verified transformation state and worker evaluation semantics are required. Retain the last committed pair in completed step history if a later step fails. A job's response history may contain successful Send/Status calls followed by errors; do not collapse it to the last response. ModelBlobId, ModelId and TrainingJobId are different identifiers. The public model reference exists only on successful training output; any extracted model in failed run history remains a partial artifact and is not a published success.

Example retrieval without any callback:

```csharp
var result = await pipeline.RunAsync();
foreach (var step in result.Steps)
foreach (var job in step.Jobs)
foreach (var response in job.Responses)
{
    // response.Response is the original typed DTO or JsonElement.
    Console.WriteLine($"{step.Module} {job.Partition} {response.Operation}");
}
```

## 11. Prediction — external to the pipeline

The supplied Predict SDK exposes `PredictClient.SendAsync<TRequest>(modelId, request, modelEncryptionKey, timeout, cancellationToken)` returning `JsonElement`. The existing request DTO is `PredictJobSendRequestModel`; its input includes `ModelBlobId`, optional `ModelFilePath`, `InputValues` (list of named JSON-valued rows), `InferenceType`, `FeatureColumns`, `DataType` and `InputLayout`.

The pipeline does not call PredictClient. The caller can use the standalone extracted joblib reference immediately in a separate call when compatible prediction features are supplied.

```csharp
if (result.Status != PipelineExecutionStatus.Succeeded || result.Model is null)
    throw new InvalidOperationException("No completed model output.");

var model = result.Model;
var request = new PredictJobSendRequestModel
{
    Input = new PredictJobSendRequestModel.PredictInputModel
    {
        ModelBlobId = model.ModelBlobId,
        // Direct joblib blob: no ZIP member path.
        ModelFilePath = null,
        InputValues = transformedInputRows,
        InferenceType = "Auto",
        FeatureColumns = model.FeatureColumns.ToList(),
        DataType = "numeric",
        InputLayout = "auto"
    }
};

var prediction = await client.PredictClient.SendAsync(
    modelId: result.ModelId,
    request: request,
    modelEncryptionKey: options.ResolveEncryptionKey(model.EncryptionKeyReference),
    cancellationToken: cancellationToken);
```

This example assumes `transformedInputRows` is already a compatible `List<Dictionary<string, JsonElement>>` for the model's verified final feature schema. A bare SVM/tree/MLP/linear-model joblib usually expects transformed features, not raw text or unscaled raw data. Do not assume the remote joblib bundles all preceding steps. Either supply identically transformed values externally using retained train-fitted artifacts, or explicitly export and verify a bundled estimator plus fitted transformations that accepts raw inputs. The current supplied SDK does not prove bundled export support. Keep direct joblib as the supported handover; do not reintroduce archive/ZIP inference. Verify live Predict API compatibility separately.

## 12. Suggested SDK folder structure

```text
ParallelModel.Sdk/
  ParallelModelClient.cs                 # initialise PipelineClient
  ML/Pipeline/
    ParallelModelPipelineClient.cs
    ParallelModelPipeline.cs
    PipelineSteps.cs                     # static declarative factories
    IPipelineStep.cs
    Models/
      PipelineInput.cs
      PipelineMode.cs
      PipelineStepKind.cs
      PipelineDatasetReference.cs
      PipelineOptions.cs
      PipelineArtifactReference.cs
      PipelinePartitionSet.cs
      PipelineModelReference.cs
      PipelineCallbacks.cs
      PipelineResponseEvent.cs
      PipelineJobResult.cs
      PipelineStepResult.cs
      PipelineRunResult.cs
      PipelineFailure.cs
    Settings/                            # per-module/algorithm settings
      ModelSelection/
      Impute/
      FeatureExtraction/
      Preprocessing/
      RandomProjection/
      FeatureSelection/
      Decomposition/
      Training/
    Steps/
      ModelSelectionPipelineStep.cs
      ImputePipelineStep.cs
      FeatureExtractionPipelineStep.cs
      PreprocessingPipelineStep.cs
      RandomProjectionPipelineStep.cs
      FeatureSelectionPipelineStep.cs
      DecompositionPipelineStep.cs
      SvmPipelineStep.cs
      TreePipelineStep.cs
      NeuralNetworkPipelineStep.cs
      LinearModelPipelineStep.cs
      EnsemblePipelineStep.cs
      NaiveBayesPipelineStep.cs
      NeighborsPipelineStep.cs
      GaussianProcessPipelineStep.cs
      KernelRidgePipelineStep.cs
      IsotonicPipelineStep.cs
    Internal/
      PipelineJobExecutor.cs
      PipelineArtifactResolver.cs
      PipelineResponseDispatcher.cs
      PipelineExecutionContext.cs
      PipelineContractValidator.cs
      ModuleAdapters/                    # typed and JSON response adapters
```

No DatasetPipelineStep or PredictPipelineStep. Do not duplicate the existing HTTP clients or add xUnit/test helper dependencies. Use a single existing `ParallelModelClient` and its authentication state.

## 13. Operational policy

Configure compute size, API timeout, polling interval, status deadline, result deadline, extraction deadline, overall cancellation, send throttle and output-key references (per module or default). Proposed defaults inherited from v1: 300-second API timeout, 30-second polling interval, 10-minute status deadline, 5-minute result deadline, 12-second minimum send interval, up to ten log attempts and five extraction attempts. All deadlines must bound individual requests and delays. These are SDK policy defaults, not service guarantees.

Use per-artifact key references: the key used to read an extracted artifact must be the key with which that artifact was written. Extraction reads the producer result with its result encryption key and writes the new blob with the selected output encryption key. The next adapter resolves that key reference; for paired training resolve train and test keys independently. Prediction uses the extracted model's encryption key. Never emit raw keys or authentication credentials in logs or callbacks.

Do not blindly retry Send after ambiguous network failure; the job may already exist. Only retry non-idempotent operations if service idempotency/deduplication is established, including Extract where retries could create extra blobs. Polling/result/log retry policy must distinguish transient failures (e.g. 429, temporary 5xx) from auth, validation or explicit job failures. Do not retry a permanent 404 as a generic eventual-consistency case. Respect cancellation in API calls, delays and observers. Best-effort CancelAsync for the active remote job is optional and must not mask the original failure; never imply remote cancellation is confirmed without evidence. Stop all downstream work on required-output failure. Keep partial history even on errors; never synthesize successful outputs. Prevent concurrent mutation/execution of a single pipeline instance; independent instances use separate run state.

## 14. Implementation milestones and acceptance tests

1. Implement Create/Configure/RunAsync, shared executor, result contracts, callbacks and automatic dataset → split → imputed partition routing. Preserve the original first milestone; explicitly label independent imputation as diagnostic if fit reuse is not available.
2. Add each transformation adapter only after actual output paths, schema and shared fitted-state contracts are established. Add FeatureExtraction, Preprocessing, RandomProjection, FeatureSelection and Decomposition. Keep optional steps genuinely optional.
3. Add SVM, Tree, NeuralNetwork and LinearModel training adapters; route the current pair and verify exact model extraction. Extend to approved additional estimators after contract tests.
4. Demonstrate a separate PredictClient call with the extracted direct joblib and compatible transformed input; do not add prediction to the pipeline.

| Test | Expected behaviour |
|---|---|
| No callbacks | All configured job lifecycles, artifacts and response histories complete |
| One local callback | Only the relevant step/operation events invoke it |
| Both global and local callbacks | Both observe original responses in documented order |
| Partition callbacks | Train/test jobs have distinct job IDs and correct source/output association |
| Automatic transfer | Every next request uses preceding required extracted blob ID(s), without cache or user assignment |
| Optional steps skipped | Direct compatible predecessor-to-successor routing |
| Wrong artifact role / duplicate model | Fail before subsequent submission or final success |
| Feature order changes | Use actual verified output feature order; unknown schema stops dependent step |
| Independent fit on test | Production trainer rejects the chain unless exact shared fit is verified |
| Typed and JSON responses | Preserve original types; adapter parsing does not replace event payload |
| Trainer | One verified paired job; extracted standalone model ID returned |
| External predict | Only caller invokes PredictClient after successful training |
| Failed train/test or extraction | Stop downstream steps, preserve partial history and no success output |
| Callback exceptions | Apply documented failure policy; no duplicate remote calls |
| Cancellation / bounded deadlines | Stop downstream work and report partial result |
| Separate key references | Correct producer-output key for next input, two distinct keys when needed |
| No storage dependency | No test caches, xUnit, mandatory local downloads or re-uploads |

## 15. Implementation checklist and integration-test standard

### 15.1 First implementation milestone (no training adapter yet)

Implement the shared lifecycle, ModelSelection and Impute first. Use explicit PreparationOnly options for the initial integration test. Set `AllowIndependentPartitionFitForDiagnostics = true` only if the existing Impute API cannot reuse a fitted training state; report the resulting pair as diagnostic. The first test must submit one ModelSelection job and, on the existing single-input API, separate train/test imputation jobs, each with their own lifecycle and responses. The test must use the extracted pair directly, not `ml.modelselection.json`. Use an existing dataset from upload/generation or test fixture as the only external input.

- [ ] Create, Configure and RunAsync public entry points.
- [ ] ModelSelection → Impute explicit development pipeline; no callbacks required.
- [ ] Original typed SDK responses and all extracted artifact references retained.
- [ ] Step and pipeline callbacks tested independently and together.
- [ ] Correct train/test extraction and in-memory routing, including failure cases.
- [ ] Numeric SimpleImputer and text SimpleImputer use explicit settings and appropriate request DTOs.
- [ ] No test cache, local CSV parsing, upload or download needed for handover.
- [ ] Document live worker fitted-state limitations rather than marking diagnostic output evaluation-ready.

### 15.2 Production expansion

- [ ] Verify worker/API support for shared fitted-state application to held-out test data, including preprocessing, vectorizers, projection and supervised selectors.
- [ ] Register transformation adapters individually only after output path and schema contracts are verified.
- [ ] Enforce strict default Training configuration and support the minimum ModelSelection → Trainer pipeline.
- [ ] Implement SVM, Tree, NeuralNetwork and LinearModel model-producing adapters first.
- [ ] Implement additional training adapters only when their concrete DTO and model extraction are verified.
- [ ] Ensure every training result returns direct extracted joblib blob and schema; no ZIP-based prediction routing.
- [ ] Demonstrate compatible external Predict call and retain transformation provenance for inference.

### 15.3 Test matrix for optionality and routing

| Case | Configure list | Expected handover |
|---|---|---|
| Minimum | ModelSelection, Tree | Split pair directly to trainer |
| Skip imputation | ModelSelection, Preprocessing, Svm | Split pair directly to preprocessing |
| Skip projection | ModelSelection, Impute, Preprocessing, FeatureSelection, LinearModel | Preprocessing pair directly to selection |
| Projection enabled | ModelSelection, RandomProjection, NeuralNetwork | Projected pair to trainer |
| Text | ModelSelection, Impute, FeatureExtraction, LinearModel | Verified shared vocabulary and labels; transformed pair to trainer |
| Repeat compatible module | ModelSelection, Preprocessing A, Preprocessing B, Tree | Each occurrence uses immediate prior output, distinct IDs/callbacks |
| All callbacks omitted | Any valid configuration | Same remote calls and same artifact selection rules |
| No training | ModelSelection, Impute | Rejected in Training; allowed only explicit PreparationOnly |
| No split | Impute, Svm | Rejected before remote Send |
| Model artifact missing | ModelSelection, Tree | Failed; no published model reference |
| Wrong target/schema | Any schema-changing step | Stop before dependent Send |
| Test transform fails | ModelSelection, Impute, Tree | No Tree Send; train partial history retained |

These are tests of the future implementation, not results already obtained. Use unit tests with fake SDK adapter delegates for orchestration ordering and failure cases; separate live integration tests for actual artifact/schema and fitted-state verification. Keep test-only response storage, environment configuration and throttling fixtures outside the SDK. Do not create or modify any of the existing unit-test cache formats merely to make the pipeline run.

## 16. Evidence, assumptions and limitations

Reviewed the supplied `ParallelModel.Sdk.zip`, especially the ML client classes and concrete request DTOs for CountVectorizer, StandardScaler, GaussianRandomProjection, SelectKBest, SVC, DecisionTreeClassifier, MLPClassifier, LogisticRegression and Predict; also `Models(10).zip` helpers (including `ML.PredictHelper.cs`, preprocessing/feature-selection/random-projection helpers) and the Dataset, ModelSelection and Impute integration-test source files. Versions 1.1 and 2.0 are historical design baselines. This version supersedes their Add-style or ambiguous preparation-only public API and prediction-as-future-pipeline-step wording. Decomposition client and PCA request were additionally checked for this final version.

Verified at source level: the requested clients exist, the five job lifecycle methods are exposed, some use DTO responses and others use JsonElement, the inspected transformations accept one input blob, inspected trainers accept a pair, and the Predict helper identifies `model/model.joblib`. Actual worker output schemas, fitted-transform reuse, all alternative algorithm capabilities and end-to-end live service behaviour have not been verified. The new factories, models, configuration interface and training gate are proposed decisions. No SDK code or worker code has been modified. The examples are design sketches, not a compiled API. Worker/API changes may be needed for a scientifically valid train-to-test transformation pipeline and raw-input inference; these are explicit prerequisites, not existing features.
