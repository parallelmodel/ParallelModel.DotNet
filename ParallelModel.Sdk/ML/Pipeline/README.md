# Unified ML pipeline

Create the pipeline with `PipelineClient.Create(modelId, pipelineOptions)` and configure exactly one dataset source first. All sources download the dataset using the Blob SDK and inspect it in memory before model selection.

```csharp
pipeline.Configure(
    PipelineSteps.DatasetGenerate(
        DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
        DatasetPredefinedValues.DatasetAlgorithmTypes.LoadBreastCancer,
        new ScikitLearnDatasetAlgorithmParams()),
    PipelineSteps.ModelSelection(modelSelectionRequestFactory),
    PipelineSteps.Impute(imputeRequestFactory),
    PipelineSteps.Preprocessing(preprocessingRequestFactory),
    PipelineSteps.Tree(treeRequestFactory),
    PipelineSteps.Predict("Auto", testInput, PipelinePredictionInputKind.Transformed));
var result = await pipeline.RunAsync(callbacks, cancellationToken);
```

Replace the first step with `PipelineSteps.DatasetUpload(filePath, targetColumn: "target")` or `PipelineSteps.DatasetExisting(blobId)`. Existing blobs are never uploaded again. Set `PipelineOptions.DatasetInspection.TargetColumn` for existing blobs (or when generated metadata does not identify a single target); set `ExistingBlobEncryptionKeyReference` if different from the default. `FileFormat`, `DataKind` and `ExcludedColumns` are optional overrides. All-string features default to Text; specify Categorical for categorical strings. CSV and TSV with headers are supported; original filename is nullable if unavailable. Format is detected from the extension or header when not specified. Large files are downloaded and parsed in memory; there is no local cache. Unsupported formats fail explicitly.

`DatasetGenerate` also accepts a factory for the original dataset SDK request DTO, for advanced options. It extracts exactly one dataset artifact (`dataset.csv` or `dataset.tsv` by default; override `artifactPath` for other names). Model selection receives the inspected schema through its existing factory argument. The original `Create(PipelineInput, options)` overload inserts the existing dataset step automatically and shifts legacy step-output key references; observed step indices now include the dataset step.

Prediction is optional and last, uses the extracted direct joblib blob, and supports the existing numeric/text prediction contract. Transformed inputs must already be in the model's fitted feature space. Raw input is rejected after transformations because fitted transformation replay is not implemented. Existing diagnostic-training and preparation-only restrictions are preserved.

All original global and per-step callbacks are preserved; `OnUpload`, `OnDownload`, `OnInspect`, `OnPredict` are optional additions. `OnResponse` observes every operation. Download events contain blob ID, filename and size instead of bytes. Results expose `Dataset` (also `Input`), `DatasetMetadata`, `FinalPartitions`, `Model`, `Prediction`, `Steps` and `Failure`.

The accompanying integration test uses the breast cancer dataset and one RunAsync call. The source changes were reviewed against the uploaded SDK signatures, but not compiled or executed because the editing environment lacked .NET 10 and live service configuration.
