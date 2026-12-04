# Dataset SDK specification

**Module:** Dataset generation  
**Source archive:** `Dataset` (13 C# files)  
**Namespace:** `ParallelModel.Sdk.ML.Dataset`  
**Client:** `ParallelModelDatasetClient` via `ParallelModelClient.DatasetClient`

## 1. Purpose and scope

Generate or retrieve datasets using a generic request model and scikit-learn or PyTorch Geometric parameter objects. The SDK exposes predefined algorithm and package identifiers.

This document describes the supplied C# SDK snapshot, not a newly proposed server contract. It follows the verification-oriented structure of `Cluster-Specification.md`. The examples below are newly constructed from the source declarations; there were no separate JSON/job example files or server controllers in this module archive. The SDK root client supplied earlier was used to confirm client registration and shared transport behavior.

## 2. Client operations and REST routes

All paths below are relative to the configured **Core API** base URI. The base path is `api/v1/ml/model/{modelId}/dataset/job`. The shared SDK attaches a bearer access token and the `X-ParallelModel-Region` header.

| SDK operation | HTTP | Relative route | Return type |
|---|---|---|---|
| `SendAsync` | POST | `api/v1/ml/model/{modelId}/dataset/job/send` | `Task<ParallelModelDatasetSendResponseModel<TAlgorithmParams>>` |
| `CancelAsync` | POST | `api/v1/ml/model/{modelId}/dataset/job/{jobId}/cancel` | `Task<ParallelModelDatasetCancelResponseModel>` |
| `StatusAsync` | GET | `api/v1/ml/model/{modelId}/dataset/job/{jobId}/status` | `Task<ParallelModelDatasetStatusResponseModel>` |
| `LogAsync` | GET | `api/v1/ml/model/{modelId}/dataset/job/{jobId}/log` | `Task<IReadOnlyList<ParallelModelDatasetLogResponseModel>>` |
| `ResultAsync` | GET | `api/v1/ml/model/{modelId}/dataset/job/{jobId}/result` | `Task<ParallelModelDatasetResultResponseModel>` |
| `ExtractAsync` | POST | `api/v1/ml/model/{modelId}/dataset/job/{jobId}/extract` | `Task<ParallelModelDatasetExtractResponseModel>` |
| `DownloadBytesAsync` | GET | `api/v1/ml/model/{modelId}/dataset/job/{jobId}/dataset/{datasetBlobId}/download` | `Task<byte[]>` |

### Method signatures

```csharp
public async Task<ParallelModelDatasetSendResponseModel<TAlgorithmParams>> SendAsync<TAlgorithmParams>(
    Guid modelId,
    ParallelModelDatasetSendRequestModel<TAlgorithmParams> request,
    string computeSize,
    string outputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
    where TAlgorithmParams : class;
public async Task<ParallelModelDatasetCancelResponseModel> CancelAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelDatasetStatusResponseModel> StatusAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<IReadOnlyList<ParallelModelDatasetLogResponseModel>> LogAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelDatasetResultResponseModel> ResultAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    string inputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<ParallelModelDatasetExtractResponseModel> ExtractAsync(
    Guid modelId,
    Guid jobId,
    string filePath,
    string computeSize,
    string inputEncryptionKey,
    string outputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
public async Task<byte[]> DownloadBytesAsync(
    Guid modelId,
    Guid jobId,
    Guid datasetBlobId,
    string computeSize,
    string inputEncryptionKey,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default);
```

### Headers and input arity

| Operation | Compute size | Input1 key | Input2 key | Output1 key |
|---|---|---|---|---|
| Send | Required | — | — | Output key |
| Cancel / status / log | Required | — | — | — |
| Result | Required | Artifact input key | — | — |
| Extract | Required | Source artifact key | — | Extracted output key |
| Download | Required | Download blob key | — | — |

Exact header names declared by the client:

- `X-ParallelModel-Compute-Size`
- `X-ParallelModel-Encryption-Key-Input1`
- `X-ParallelModel-Encryption-Key-Output1`

Encryption keys passed through header parameters must be non-empty valid Base64 strings that decode to exactly 32 bytes. Treat keys as secrets and do not log them.
Compute size is required and trimmed before sending. The client does not enumerate allowed compute-size values.
The send request also exposes optional body fields `input_blob_id` and `input_encryption_key`; the send method itself sends only the Output1 encryption header. Their server-side semantics are not verified.

### Result, extraction and download defaults

- Result: no event-type or file-name query is sent by the SDK.
- Extract: POST `extract` with required `filepath` query (parameter `filePath`).
- Download: GET `dataset/{datasetBlobId}/download`, accepting `*/*`; returns bytes.

## 3. Request contracts and algorithm identifiers

The tables report the C# declarations: `required` is a C# initialization requirement, `[Required]` and other attributes are DataAnnotations, and nullable types are shown explicitly. An absent initializer is not a server default. The SDK does not recursively invoke DataAnnotations validation in `SendAsync`.

### Dataset identifiers

The following are constants exposed by the SDK, not a verified server availability list. Match the identifier to its package and parameter object.

#### `DatasetAlgorithmTypes`

| Constant | Wire value |
|---|---|
| `Fetch20Newsgroups` | `fetch_20newsgroups` |
| `Fetch20NewsgroupsVectorized` | `fetch_20newsgroups_vectorized` |
| `FetchCaliforniaHousing` | `fetch_california_housing` |
| `FetchCovtype` | `fetch_covtype` |
| `FetchKddcup99` | `fetch_kddcup99` |
| `FetchOpenml` | `fetch_openml` |
| `FetchRcv1` | `fetch_rcv1` |
| `LoadBreastCancer` | `load_breast_cancer` |
| `LoadDiabetes` | `load_diabetes` |
| `LoadIris` | `load_iris` |
| `LoadLinnerud` | `load_linnerud` |
| `LoadSvmlightFile` | `load_svmlight_file` |
| `LoadWine` | `load_wine` |
| `MakeBiclusters` | `make_biclusters` |
| `MakeBlobs` | `make_blobs` |
| `MakeCheckerboard` | `make_checkerboard` |
| `MakeCircles` | `make_circles` |
| `MakeClassification` | `make_classification` |
| `MakeFriedman1` | `make_friedman1` |
| `MakeFriedman2` | `make_friedman2` |
| `MakeFriedman3` | `make_friedman3` |
| `MakeGaussianQuantiles` | `make_gaussian_quantiles` |
| `MakeHastie102` | `make_hastie_10_2` |
| `MakeLowRankMatrix` | `make_low_rank_matrix` |
| `MakeMoons` | `make_moons` |
| `MakeMultilabelClassification` | `make_multilabel_classification` |
| `MakeRegression` | `make_regression` |
| `MakeSparseCodedSignal` | `make_sparse_coded_signal` |
| `MakeSparseSpdMatrix` | `make_sparse_spd_matrix` |
| `MakeSparseUncorrelated` | `make_sparse_uncorrelated` |
| `MakeSpdMatrix` | `make_spd_matrix` |
| `MakeSwissRoll` | `make_swiss_roll` |
| `MakeSCurve` | `make_s_curve` |
| `BAGraph` | `BAGraph` |
| `ERGraph` | `ERGraph` |
| `GridGraph` | `GridGraph` |
| `TreeGraph` | `TreeGraph` |
| `AmazonBook` | `AmazonBook` |
| `AMiner` | `AMiner` |
| `DBLP` | `DBLP` |
| `DBP15K` | `DBP15K` |
| `HGBDataset` | `HGBDataset` |
| `IGMCDataset` | `IGMCDataset` |
| `IMDB` | `IMDB` |
| `LastFM` | `LastFM` |
| `MovieLens` | `MovieLens` |
| `MovieLens100K` | `MovieLens100K` |
| `MovieLens1M` | `MovieLens1M` |
| `OGBMAG` | `OGB_MAG` |
| `OPFDataset` | `OPFDataset` |
| `OSEGVCS` | `OSE_GVCS` |
| `Actor` | `Actor` |
| `Airports` | `Airports` |
| `Amazon` | `Amazon` |
| `AQSOL` | `AQSOL` |
| `AttributedGraphDataset` | `AttributedGraphDataset` |
| `BitcoinOTC` | `BitcoinOTC` |
| `BrcaTcga` | `BrcaTcga` |
| `CitationFull` | `CitationFull` |
| `CityNetwork` | `CityNetwork` |
| `Coauthor` | `Coauthor` |
| `CoMA` | `CoMA` |
| `CoraFull` | `CoraFull` |
| `CWQDataset` | `CWQDataset` |
| `DeezerEurope` | `DeezerEurope` |
| `DGraphFin` | `DGraphFin` |
| `DynamicFAUST` | `DynamicFAUST` |
| `EllipticBitcoinDataset` | `EllipticBitcoinDataset` |
| `EllipticBitcoinTemporalDataset` | `EllipticBitcoinTemporalDataset` |
| `EmailEUCore` | `EmailEUCore` |
| `Entities` | `Entities` |
| `FacebookPagePage` | `FacebookPagePage` |
| `FAUST` | `FAUST` |
| `FB15K237` | `FB15k_237` |
| `Flickr` | `Flickr` |
| `GDELT` | `GDELT` |
| `GDELTLite` | `GDELTLite` |
| `GEDDataset` | `GEDDataset` |
| `GemsecDeezer` | `GemsecDeezer` |
| `GeometricShapes` | `GeometricShapes` |
| `GitHub` | `GitHub` |
| `GitMolDataset` | `GitMolDataset` |
| `GNNBenchmarkDataset` | `GNNBenchmarkDataset` |
| `GraphLandDataset` | `GraphLandDataset` |
| `HeterophilousGraphDataset` | `HeterophilousGraphDataset` |
| `HydroNet` | `HydroNet` |
| `ICEWS18` | `ICEWS18` |
| `InstructMolDataset` | `InstructMolDataset` |
| `JODIEDataset` | `JODIEDataset` |
| `KarateClub` | `KarateClub` |
| `LastFMAsia` | `LastFMAsia` |
| `LINKXDataset` | `LINKXDataset` |
| `LRGBDataset` | `LRGBDataset` |
| `MalNetTiny` | `MalNetTiny` |
| `MD17` | `MD17` |
| `MedShapeNet` | `MedShapeNet` |
| `MNISTSuperpixels` | `MNISTSuperpixels` |
| `ModelNet` | `ModelNet` |
| `MoleculeGPTDataset` | `MoleculeGPTDataset` |
| `MoleculeNet` | `MoleculeNet` |
| `MyketDataset` | `MyketDataset` |
| `NELL` | `NELL` |
| `NeuroGraphDataset` | `NeuroGraphDataset` |
| `OMDB` | `OMDB` |
| `PascalPF` | `PascalPF` |
| `PascalVOCKeypoints` | `PascalVOCKeypoints` |
| `PCPNetDataset` | `PCPNetDataset` |
| `PCQM4Mv2` | `PCQM4Mv2` |
| `Planetoid` | `Planetoid` |
| `PolBlogs` | `PolBlogs` |
| `PPI` | `PPI` |
| `ProteinMPNNDataset` | `ProteinMPNNDataset` |
| `QM7B` | `QM7b` |
| `QM9` | `QM9` |
| `Reddit` | `Reddit` |
| `Reddit2` | `Reddit2` |
| `RelLinkPredDataset` | `RelLinkPredDataset` |
| `S3DIS` | `S3DIS` |
| `ShapeNet` | `ShapeNet` |
| `SHREC2016` | `SHREC2016` |
| `SNAPDataset` | `SNAPDataset` |
| `SuiteSparseMatrixCollection` | `SuiteSparseMatrixCollection` |
| `TAGDataset` | `TAGDataset` |
| `Teeth3DS` | `Teeth3DS` |
| `TOSCA` | `TOSCA` |
| `TUDataset` | `TUDataset` |
| `Twitch` | `Twitch` |
| `UPFD` | `UPFD` |
| `WebKB` | `WebKB` |
| `WebQSPDataset` | `WebQSPDataset` |
| `WikiCS` | `WikiCS` |
| `Wikidata5M` | `Wikidata5M` |
| `WikipediaNetwork` | `WikipediaNetwork` |
| `WILLOWObjectClass` | `WILLOWObjectClass` |
| `WordNet18` | `WordNet18` |
| `WordNet18RR` | `WordNet18RR` |
| `Yelp` | `Yelp` |
| `ZINC` | `ZINC` |
| `CornellTemporalHyperGraphDataset` | `CornellTemporalHyperGraphDataset` |
| `CycleMotif` | `CycleMotif` |
| `GridMotif` | `GridMotif` |
| `HouseMotif` | `HouseMotif` |
| `BA2MotifDataset` | `BA2MotifDataset` |
| `BAMultiShapesDataset` | `BAMultiShapesDataset` |
| `BAShapes` | `BAShapes` |
| `ExplainerDataset` | `ExplainerDataset` |
| `FakeDataset` | `FakeDataset` |
| `FakeHeteroDataset` | `FakeHeteroDataset` |
| `InfectionDataset` | `InfectionDataset` |
| `MixHopSyntheticDataset` | `MixHopSyntheticDataset` |
| `RandomPartitionGraphDataset` | `RandomPartitionGraphDataset` |
| `StochasticBlockModelDataset` | `StochasticBlockModelDataset` |

#### `DatasetPackageTypes`

| Constant | Wire value |
|---|---|
| `ScikitLearn` | `scikit-learn` |
| `TorchGeometric` | `torch-geometric` |

#### `DatasetRecordTypes`

| Constant | Wire value |
|---|---|
| `Generic` | `Generic` |

#### `DatasetAccessTiers`

| Constant | Wire value |
|---|---|
| `Hot` | `Hot` |

## 4. Example request and C# invocation

**Illustrative only:** replace the UUIDs, column names, file paths and keys with values from your actual model and input artifacts. The example is shaped to the SDK request contract; algorithm compatibility and runtime behavior are not tested.

Request type: `ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>`.

```json
{
  "input": {
    "package_type": "scikit-learn",
    "algorithm_type": "load_diabetes",
    "algorithm_params": {
      "scaled": true
    },
    "allow_network": false
  },
  "output": {
    "name": "dataset-example",
    "record_type": "Generic",
    "access_tier": "Hot",
    "tags": []
  },
  "request_timeout_seconds": 300
}
```

The example JSON can be stored as `request.json`. With an already authenticated/configured `ParallelModelClient client` and a valid `Guid modelId`:

```csharp
using System.Text.Json;
using ParallelModel.Sdk.ML.Dataset.Models;
 
ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams> request =
    JsonSerializer.Deserialize<ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>>(
        await File.ReadAllTextAsync("request.json"))
    ?? throw new InvalidOperationException("Request JSON is null.");

ParallelModelDatasetSendResponseModel<ScikitLearnDatasetAlgorithmParams> response = await client.DatasetClient.SendAsync(
    modelId, request, computeSize, outputEncryptionKey);
```

The variables for compute size and encryption keys are supplied by the caller, not embedded in the example. The Dataset response may echo an `encryption_key` field in its nested output object; redact it before logging or sharing the response.

### Job lifecycle

1. Submit a request and retain the returned job identifier (for raw JSON responses, inspect the actual payload shape first).
2. Query `StatusAsync` and `LogAsync` with the same model, job and compute size. Apply a bounded polling interval and cancellation token in the caller; these methods do not poll automatically.
3. After the service reports successful completion, retrieve `ResultAsync` with the correct artifact input key.
4. Select an actual artifact path from the result or logs; do not assume a filename exists simply because it is common in another module.
5. Call `ExtractAsync` with source and output keys if a new extracted blob is needed. Use its uploaded blob identifier when available.
6. Download bytes with the key that belongs to the blob being downloaded. Cancellation is a separate API request via `CancelAsync`.


## 5. Complete request field reference

Each declaration below is grouped by source file and model class. Empty parameter classes serialize as empty objects when instantiated.

### `ParallelModelDatasetSendRequestModel`

Source: `Models/ParallelModelDatasetSendRequestModel.cs`.

#### `ParallelModelDatasetSendRequestModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `input` | `Input`: `InputModel?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Input configuration object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Worker request timeout in seconds; distinct from SDK HTTP timeout |
| `output` | `Output`: `OutputModel?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Output metadata object |

#### `InputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `algorithm_type` | `AlgorithmType`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Algorithm discriminator |
| `package_type` | `PackageType`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Dataset library/package identifier |
| `algorithm_params` | `AlgorithmParams`: `TAlgorithmParams?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Algorithm-specific parameter object |
| `allow_network` | `AllowNetwork`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Whether to allow network access |
| `input_blob_id` | `InputBlobId`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Existing input data blob identifier |
| `input_encryption_key` | `InputEncryptionKey`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Input encryption key in dataset request body |

#### `OutputModel`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `name` | `Name`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Output name |
| `description` | `Description`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Output description |
| `record_type` | `RecordType`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Storage record type |
| `access_tier` | `AccessTier`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Storage access tier |
| `tags` | `Tags`: `List<string>?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Output tags |


### `ScikitLearnDatasetAlgorithmParams`

Source: `Models/ScikitLearnDatasetAlgorithmParams.cs`.

#### `ScikitLearnDatasetAlgorithmParams`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `allow_unlabeled` | `AllowUnlabeled`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Allow unlabeled. See the declared type and validation. |
| `alpha` | `Alpha`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Alpha. See the declared type and validation. |
| `centers` | `Centers`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Centers. See the declared type and validation. |
| `cluster_std` | `ClusterStd`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Cluster std. See the declared type and validation. |
| `coef` | `Coef`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Coef. See the declared type and validation. |
| `data_id` | `DataId`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Data id. See the declared type and validation. |
| `delay` | `Delay`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Delay. See the declared type and validation. |
| `effective_rank` | `EffectiveRank`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Effective rank. See the declared type and validation. |
| `factor` | `Factor`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Factor. See the declared type and validation. |
| `flip_y` | `FlipY`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Flip y. See the declared type and validation. |
| `n_classes` | `NClasses`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N classes. See the declared type and validation. |
| `n_clusters` | `NClusters`: `JsonElement?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N clusters. See the declared type and validation. |
| `n_clusters_per_class` | `NClustersPerClass`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N clusters per class. See the declared type and validation. |
| `n_components` | `NComponents`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Number of projected components or other supported representation |
| `n_dim` | `NDim`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N dim. See the declared type and validation. |
| `n_features` | `NFeatures`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Number of features |
| `n_informative` | `NInformative`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N informative. See the declared type and validation. |
| `n_labels` | `NLabels`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N labels. See the declared type and validation. |
| `n_nonzero_coefs` | `NNonzeroCoefs`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N nonzero coefs. See the declared type and validation. |
| `n_redundant` | `NRedundant`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N redundant. See the declared type and validation. |
| `n_repeated` | `NRepeated`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N repeated. See the declared type and validation. |
| `n_retries` | `NRetries`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N retries. See the declared type and validation. |
| `n_samples` | `NSamples`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Number of samples |
| `n_targets` | `NTargets`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | N targets. See the declared type and validation. |
| `noise` | `Noise`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Noise. See the declared type and validation. |
| `normalize` | `Normalize`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Normalize. See the declared type and validation. |
| `percent10` | `Percent10`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Percent10. See the declared type and validation. |
| `random_state` | `RandomState`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Random seed |
| `remove` | `Remove`: `List<string>?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Remove. See the declared type and validation. |
| `return_centers` | `ReturnCenters`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Return centers. See the declared type and validation. |
| `scaled` | `Scaled`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Whether to use scaled data |
| `shape` | `Shape`: `List<int>?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Shape. See the declared type and validation. |
| `subset` | `Subset`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Subset. See the declared type and validation. |
| `tail_strength` | `TailStrength`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Tail strength. See the declared type and validation. |


### `TorchGeometricDatasetAlgorithmParams`

Source: `Models/TorchGeometricDatasetAlgorithmParams.cs`.

#### `TorchGeometricDatasetAlgorithmParams`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `augmented` | `Augmented`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Augmented. See the declared type and validation. |
| `average_degree` | `AverageDegree`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Average degree. See the declared type and validation. |
| `avg_degree` | `AvgDegree`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Avg degree. See the declared type and validation. |
| `avg_num_channels` | `AvgNumChannels`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Avg num channels. See the declared type and validation. |
| `avg_num_nodes` | `AvgNumNodes`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Avg num nodes. See the declared type and validation. |
| `block_sizes` | `BlockSizes`: `List<int>?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Block sizes. See the declared type and validation. |
| `case_name` | `CaseName`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Case name. See the declared type and validation. |
| `categories` | `Categories`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Categories. See the declared type and validation. |
| `category` | `Category`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Category. See the declared type and validation. |
| `dataset` | `Dataset`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Dataset. See the declared type and validation. |
| `depth` | `Depth`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Depth. See the declared type and validation. |
| `edge_prob` | `EdgeProb`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Edge prob. See the declared type and validation. |
| `edge_probs` | `EdgeProbs`: `List<List<double>>?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Edge probs. See the declared type and validation. |
| `feature` | `Feature`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Feature. See the declared type and validation. |
| `graph_generator` | `GraphGenerator`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Graph generator. See the declared type and validation. |
| `graph_generator_kwargs` | `GraphGeneratorKwargs`: `DatasetGraphGeneratorKwargs?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Graph generator kwargs. See the declared type and validation. |
| `group` | `Group`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Group. See the declared type and validation. |
| `height` | `Height`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Height. See the declared type and validation. |
| `hetero` | `Hetero`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Hetero. See the declared type and validation. |
| `homophily` | `Homophily`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Homophily. See the declared type and validation. |
| `max_path_length` | `MaxPathLength`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Max path length. See the declared type and validation. |
| `motif_generator` | `MotifGenerator`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Motif generator. See the declared type and validation. |
| `name` | `Name`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Output name |
| `node_homophily_ratio` | `NodeHomophilyRatio`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Node homophily ratio. See the declared type and validation. |
| `num_channels` | `NumChannels`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num channels. See the declared type and validation. |
| `num_classes` | `NumClasses`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num classes. See the declared type and validation. |
| `num_edge_types` | `NumEdgeTypes`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num edge types. See the declared type and validation. |
| `num_edges` | `NumEdges`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num edges. See the declared type and validation. |
| `num_graphs` | `NumGraphs`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num graphs. See the declared type and validation. |
| `num_groups` | `NumGroups`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num groups. See the declared type and validation. |
| `num_infected_nodes` | `NumInfectedNodes`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num infected nodes. See the declared type and validation. |
| `num_motifs` | `NumMotifs`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num motifs. See the declared type and validation. |
| `num_node_types` | `NumNodeTypes`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num node types. See the declared type and validation. |
| `num_nodes` | `NumNodes`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num nodes. See the declared type and validation. |
| `num_nodes_per_class` | `NumNodesPerClass`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num nodes per class. See the declared type and validation. |
| `pair` | `Pair`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Pair. See the declared type and validation. |
| `partiality` | `Partiality`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Partiality. See the declared type and validation. |
| `preprocess` | `Preprocess`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Preprocess. See the declared type and validation. |
| `root` | `Root`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Root. See the declared type and validation. |
| `setting` | `Setting`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Setting. See the declared type and validation. |
| `size` | `Size`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Size. See the declared type and validation. |
| `split` | `Split`: `JsonElement?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Split. See the declared type and validation. |
| `subset` | `Subset`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Subset. See the declared type and validation. |
| `task` | `Task`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Task. See the declared type and validation. |
| `test_area` | `TestArea`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Test area. See the declared type and validation. |
| `tokenizer_name` | `TokenizerName`: `string?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Tokenizer name. See the declared type and validation. |
| `train` | `Train`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Train. See the declared type and validation. |
| `use_node_attr` | `UseNodeAttr`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Use node attr. See the declared type and validation. |
| `use_pcst` | `UsePcst`: `bool?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Use pcst. See the declared type and validation. |
| `width` | `Width`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Width. See the declared type and validation. |


### `DatasetGraphGeneratorKwargs`

Source: `Models/DatasetGraphGeneratorKwargs.cs`.

#### `DatasetGraphGeneratorKwargs`

| JSON field | C# property / type | Declaration / constraints | Description |
|---|---|---|---|
| `edge_prob` | `EdgeProb`: `double?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Edge prob. See the declared type and validation. |
| `num_edges` | `NumEdges`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num edges. See the declared type and validation. |
| `num_nodes` | `NumNodes`: `int?` | Not C# `required`; `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Num nodes. See the declared type and validation. |


## 6. Response models and decoding


### `ParallelModelDatasetCancelResponseModel`

Source: `Models/ParallelModelDatasetCancelResponseModel.cs`.

#### `Success`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `start_time` | `StartTime`: `DateTimeOffset` | — | Operation start timestamp |
| `end_time` | `EndTime`: `DateTimeOffset` | — | Operation end timestamp |
| `elapsed_milliseconds` | `ElapsedMilliseconds`: `double` | — | Elapsed time in milliseconds |
| `job_id` | `JobId`: `Guid` | — | Job identifier |
| `status` | `Status`: `string` | Default `string.Empty` | Status value returned by API |
| `topic` | `Topic`: `string` | Default `string.Empty` | Messaging topic |
| `subscription` | `Subscription`: `string` | Default `string.Empty` | Messaging subscription |

#### `Error`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `status_code` | `StatusCode`: `int` | — | Status code. See the declared type and validation. |
| `ok` | `Ok`: `bool` | — | Ok. See the declared type and validation. |
| `error_code` | `ErrorCode`: `string?` | — | Error code |
| `detail` | `Detail`: `string` | Default `string.Empty` | Error details |
| `trace_id` | `TraceId`: `string?` | — | Diagnostic trace identifier |

**Decoding checks / errors declared in source**

- `"The cancel response must be a JSON object."`
- `"'response' must be a JSON object."`
- `"'data' must be a JSON object."`
- `"JSON does not match a dataset cancel success or error response."`
- `$"Could not deserialize {typeof(T).Name} response."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.


### `ParallelModelDatasetExtractResponseModel`

Source: `Models/ParallelModelDatasetExtractResponseModel.cs`.

#### `ParallelModelDatasetExtractResponseModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `start_time` | `StartTime`: `DateTimeOffset` | — | Operation start timestamp |
| `end_time` | `EndTime`: `DateTimeOffset` | — | Operation end timestamp |
| `elapsed_milliseconds` | `ElapsedMilliseconds`: `double` | — | Elapsed time in milliseconds |
| `status` | `Status`: `string` | Default `string.Empty` | Status value returned by API |
| `model_id` | `ModelId`: `Guid` | — | Model identifier |
| `source_blob_id` | `SourceBlobId`: `Guid` | — | Source archive/blob identifier |
| `uploaded_blob_id` | `UploadedBlobId`: `Guid` | — | Newly uploaded extracted blob identifier |
| `filename` | `Filename`: `string` | Default `string.Empty` | Extracted file name |
| `source_path` | `SourcePath`: `string` | Default `string.Empty` | Path in source artifact |
| `source_format` | `SourceFormat`: `string` | Default `string.Empty` | Source format |
| `size_bytes` | `SizeBytes`: `long` | — | Size in bytes |
| `upload_status_code` | `UploadStatusCode`: `int` | — | Upload status code |

**Decoding checks / errors declared in source**

- `"Dataset extract response JSON was null."`
- `"Expected a dataset extract response JSON object."`


### `ParallelModelDatasetLogResponseModel`

Source: `Models/ParallelModelDatasetLogResponseModel.cs`.

#### `ParallelModelDatasetLogResponseModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `timestamp` | `Timestamp`: `DateTimeOffset` | — | Log entry timestamp |
| `log` | `Log`: `JsonElement` | — | Log entry contents |

**Decoding checks / errors declared in source**

- `"Job log response must contain a JSON array."`
- `$"Log entry [{index}] has an invalid or missing timestamp."`
- `$"Log entry [{index}] is missing log."`
- `$"Log entry [{index}] log must be a JSON object."`
- `$"Log entry [{index}] log must be a JSON object or an encoded JSON object string."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelDatasetResultResponseModel`

Source: `Models/ParallelModelDatasetResultResponseModel.cs`.

#### `ParallelModelDatasetResultResponseModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `jobId` | `JobId`: `Guid` | — | Job identifier (camel-case wire name) |
| `execution` | `Execution`: `ExecutionModel?` | — | Execution. See the declared type and validation. |
| `package_type` | `PackageType`: `string?` | — | Dataset library/package identifier |
| `algorithm_type` | `AlgorithmType`: `string?` | — | Algorithm discriminator |
| `stats` | `Stats`: `StatsModel?` | — | Reported statistics |
| `effective_params` | `EffectiveParams`: `Dictionary<string, JsonElement>?` | — | Effective parameter values |
| `metadata` | `Metadata`: `MetadataModel?` | — | Dataset metadata |
| `warnings` | `Warnings`: `List<JsonElement>?` | — | Reported warnings |
| `runtime` | `Runtime`: `RuntimeModel?` | — | Runtime information |
| `artifact_format` | `ArtifactFormat`: `string?` | — | Reported artifact format |
| `artifact_archive` | `ArtifactArchive`: `string?` | — | Reported artifact archive |
| `artifact_files` | `ArtifactFiles`: `List<string>?` | — | Artifact file paths reported by the response |

#### `ExecutionModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `executionName` | `ExecutionName`: `string?` | — | Executionname. See the declared type and validation. |
| `jobName` | `JobName`: `string?` | — | Jobname. See the declared type and validation. |
| `container` | `Container`: `ContainerModel?` | — | Container. See the declared type and validation. |

#### `ContainerModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `hostname` | `Hostname`: `string?` | — | Hostname. See the declared type and validation. |
| `replicaName` | `ReplicaName`: `string?` | — | Replicaname. See the declared type and validation. |
| `processId` | `ProcessId`: `int?` | — | Processid. See the declared type and validation. |

#### `StatsModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `row_count` | `RowCount`: `int?` | — | Row count. See the declared type and validation. |
| `column_count` | `ColumnCount`: `int?` | — | Column count. See the declared type and validation. |
| `feature_count` | `FeatureCount`: `int?` | — | Feature count. See the declared type and validation. |
| `target_count` | `TargetCount`: `int?` | — | Target count. See the declared type and validation. |
| `feature_columns` | `FeatureColumns`: `List<string>?` | — | Feature column names |
| `target_columns` | `TargetColumns`: `List<string>?` | — | Target columns. See the declared type and validation. |
| `missing_cell_count` | `MissingCellCount`: `int?` | — | Missing cell count. See the declared type and validation. |
| `file_format` | `FileFormat`: `string?` | — | Input data file format |
| `task_type` | `TaskType`: `string?` | — | Task type. See the declared type and validation. |
| `source_kind` | `SourceKind`: `string?` | — | Source kind. See the declared type and validation. |

#### `MetadataModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `dataset_name` | `DatasetName`: `string?` | — | Dataset name. See the declared type and validation. |
| `sklearn_version` | `SklearnVersion`: `string?` | — | Sklearn version. See the declared type and validation. |
| `description_excerpt` | `DescriptionExcerpt`: `string?` | `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Description excerpt. See the declared type and validation. |
| `target_names` | `TargetNames`: `List<string>?` | `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Target names. See the declared type and validation. |
| `storage` | `Storage`: `string?` | `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Storage. See the declared type and validation. |
| `nonzero_count` | `NonzeroCount`: `long?` | `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Nonzero count. See the declared type and validation. |
| `matrix_shape` | `MatrixShape`: `List<int>?` | `JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)` | Matrix shape. See the declared type and validation. |

#### `RuntimeModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `captured_at_utc` | `CapturedAtUtc`: `DateTimeOffset?` | — | Captured at utc. See the declared type and validation. |
| `python` | `Python`: `PythonModel?` | — | Python. See the declared type and validation. |
| `packages` | `Packages`: `Dictionary<string, string>?` | — | Packages. See the declared type and validation. |
| `environment` | `Environment`: `EnvironmentModel?` | — | Environment. See the declared type and validation. |

#### `PythonModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `version` | `Version`: `string?` | — | Version. See the declared type and validation. |
| `implementation` | `Implementation`: `string?` | — | Implementation. See the declared type and validation. |

#### `EnvironmentModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `os` | `Os`: `string?` | — | Os. See the declared type and validation. |
| `os_release` | `OsRelease`: `string?` | — | Os release. See the declared type and validation. |
| `architecture` | `Architecture`: `string?` | — | Architecture. See the declared type and validation. |
| `region` | `Region`: `string?` | — | Region. See the declared type and validation. |

**Decoding checks / errors declared in source**

- `"Dataset result response must be a JSON object."`
- `"Dataset result response is missing jobId, algorithm_type or stats."`

JSON decoding errors are wrapped in `ParallelModelResponseDecodeException` where the parser catches `JsonException`.


### `ParallelModelDatasetSendResponseModel`

Source: `Models/ParallelModelDatasetSendResponseModel.cs`.

#### `ParallelModelDatasetSendResponseModel`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `start_time` | `StartTime`: `DateTimeOffset` | — | Operation start timestamp |
| `end_time` | `EndTime`: `DateTimeOffset` | — | Operation end timestamp |
| `elapsed_milliseconds` | `ElapsedMilliseconds`: `double` | — | Elapsed time in milliseconds |
| `status` | `Status`: `string?` | — | Status value returned by API |
| `job_id` | `JobId`: `Guid` | — | Job identifier |
| `topic` | `Topic`: `string?` | — | Messaging topic |
| `subscription` | `Subscription`: `string?` | — | Messaging subscription |
| `send_request_model` | `SendRequestModel`: `SendRequestResponse?` | — | Echoed send request information |

#### `SendRequestResponse`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `job_id` | `JobId`: `Guid` | — | Job identifier |
| `json` | `Json`: `SendRequestJson?` | — | Json. See the declared type and validation. |
| `topic` | `Topic`: `string?` | — | Messaging topic |
| `subscription` | `Subscription`: `string?` | — | Messaging subscription |

#### `SendRequestJson`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `job_id` | `JobId`: `Guid` | — | Job identifier |
| `model_id` | `ModelId`: `Guid` | — | Model identifier |
| `input` | `Input`: `ParallelModelDatasetSendRequestModel<TAlgorithmParams>.InputModel?` | — | Input configuration object |
| `request_timeout_seconds` | `RequestTimeoutSeconds`: `int?` | — | Worker request timeout in seconds; distinct from SDK HTTP timeout |
| `output` | `Output`: `OutputResponse?` | — | Output metadata object |

#### `OutputResponse`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `name` | `Name`: `string?` | — | Output name |
| `description` | `Description`: `string?` | — | Output description |
| `record_type` | `RecordType`: `string?` | — | Storage record type |
| `access_tier` | `AccessTier`: `string?` | — | Storage access tier |
| `tags` | `Tags`: `List<string>?` | — | Output tags |
| `encryption_key` | `EncryptionKey`: `string?` | — | Encryption key. See the declared type and validation. |


### `ParallelModelDatasetStatusResponseModel`

Source: `Models/ParallelModelDatasetStatusResponseModel.cs`.

#### `Success`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `start_time` | `StartTime`: `DateTimeOffset` | — | Operation start timestamp |
| `end_time` | `EndTime`: `DateTimeOffset` | — | Operation end timestamp |
| `elapsed_milliseconds` | `ElapsedMilliseconds`: `double` | — | Elapsed time in milliseconds |
| `job_id` | `JobId`: `Guid` | — | Job identifier |
| `status` | `Status`: `string` | Default `string.Empty` | Status value returned by API |
| `topic` | `Topic`: `string` | Default `string.Empty` | Messaging topic |
| `subscription` | `Subscription`: `string` | Default `string.Empty` | Messaging subscription |

#### `Error`

| JSON field | C# property / type | Default / attributes | Description |
|---|---|---|---|
| `status_code` | `StatusCode`: `int` | — | Status code. See the declared type and validation. |
| `ok` | `Ok`: `bool` | — | Ok. See the declared type and validation. |
| `error_code` | `ErrorCode`: `string?` | — | Error code |
| `detail` | `Detail`: `string` | Default `string.Empty` | Error details |
| `trace_id` | `TraceId`: `string?` | — | Diagnostic trace identifier |

**Decoding checks / errors declared in source**

- `"The status response must be a JSON object."`
- `"'response' must be a JSON object."`
- `"'data' must be a JSON object."`
- `"JSON does not match a dataset status success or error response."`
- `$"Could not deserialize {typeof(T).Name} response."`

Wrapper recognition: `response`, `data`. See the parser for exact shape rules.


## 7. Client-side validation and transport

- Non-empty model UUIDs are checked before constructing routes. Job and blob UUIDs are checked where used.
- Null send requests are rejected by `ArgumentNullException.ThrowIfNull`.
- Encryption key errors and invalid required route/query values raise `ParallelModelConfigurationException`.
- The shared client applies a linked HTTP timeout and caller cancellation token; this is separate from the request payload timeout.
- The shared transport attaches authentication, may refresh once on HTTP 401 if configured, and raises API errors for unsuccessful HTTP responses before the module receives a success payload.
- Malformed response JSON may raise `JsonException` or `ParallelModelResponseDecodeException`, depending on the parser.
- The request DTO validation messages listed above describe model validation, not automatic enforcement by the send method.

## 8. Verification and limitations

- Reviewed `Dataset(8).zip` and its 13 C# files; source paths and declarations are listed in the references above.
- REST routes, method signatures, header names, return types and field attributes were extracted from the provided SDK source. Across the source files, 219 JSON-annotated property declarations were identified.
- The representative request was statically checked for declared JSON field names and presence of C# `required` fields; it is generated from the contract; no original controller or job/send example JSON was present in this module archive, so controller parity and original example parity cannot be asserted.
- No server calls, compilation, integration tests, artifact-content checks or algorithm execution were performed.
- This documentation does not modify the SDK source files or archives.
