using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.ML.Pipeline.Models;

namespace ParallelModel.Sdk.ML.Pipeline.Internal;

/// <summary>Executes dataset generation, upload, existing-blob acquisition and inspection steps.</summary>
internal static class PipelineDatasetExecutor
{
    /// <summary>Generates and inspects a dataset for the pipeline.</summary>
    /// <typeparam name="T">The type to deserialize from JSON.</typeparam>
    /// <param name="context">The current pipeline execution context.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="target">The target column override, if supplied.</param>
    /// <param name="kind">The data kind override, if supplied.</param>
    /// <param name="artifactPath">The requested artifact path, if supplied.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    internal static async Task GenerateAsync<T>(RunContext context, ParallelModelDatasetSendRequestModel<T> request,
        string? target, PipelineDataKind? kind, string? artifactPath) where T : class
    {
        var client = context.Client.DatasetClient;
        Guid modelId = context.ModelId;
        string compute = context.Options.ComputeSize;
        string keyRef = context.OutputKeyReference;
        string key = context.Key(keyRef);
        TimeSpan timeout = context.Options.ApiTimeout;
        var operations = new JobOperations(
            async token => await client.SendAsync(modelId, request, compute, key, timeout, token).ConfigureAwait(false),
            async (id, token) => await client.StatusAsync(modelId, id, compute, timeout, token).ConfigureAwait(false),
            async (id, token) => await client.LogAsync(modelId, id, compute, timeout, token).ConfigureAwait(false),
            async (id, token) => await client.ResultAsync(modelId, id, compute, key, timeout, token).ConfigureAwait(false),
            async (id, path, token) => await client.ExtractAsync(modelId, id, path, compute, key, key, timeout, token).ConfigureAwait(false));
        var job = await context.RunJobAsync(PipelinePartition.Dataset, [], operations,
            path => (IsDataset(path) ? "dataset" : "auxiliary", PipelinePartition.Dataset), ["dataset"],
            extractAuxiliary: false).ConfigureAwait(false);
        bool IsDataset(string path) => artifactPath is not null
            ? path.Replace('\\', '/').Equals(artifactPath.Replace('\\', '/'), StringComparison.Ordinal)
            : PipelineArtifactResolver.Named(path, "dataset.csv") || PipelineArtifactResolver.Named(path, "dataset.tsv");
        var artifact = PipelineArtifactResolver.Required(job.Artifacts, "dataset");
        var result = (ParallelModelDatasetResultResponseModel)job.ResultResponse!;
        await InspectAsync(context, artifact.BlobId, keyRef, PipelineArtifactResolver.FileName(artifact.ArtifactPath),
            target, kind, result.Stats?.FeatureColumns, result.Stats?.TargetColumns).ConfigureAwait(false);
    }

    /// <summary>Uploads a local dataset and inspects the uploaded blob.</summary>
    /// <param name="context">The current pipeline execution context.</param>
    /// <param name="path">The file or artifact path.</param>
    /// <param name="target">The target column override, if supplied.</param>
    /// <param name="kind">The data kind override, if supplied.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    internal static async Task UploadAsync(RunContext context, string path, string? target, PipelineDataKind? kind)
    {
        string fileName = Path.GetFileName(path);
        string keyRef = context.OutputKeyReference;
        Guid blobId = Guid.Empty;
        await context.RunDirectAsync(PipelineOperation.Upload, PipelinePartition.Dataset, [],
            token => context.Client.BlobClient.UploadAsync(context.ModelId, path, context.Key(keyRef), fileName,
                tags: ["datasets", "pipeline"], timeout: context.Options.ApiTimeout, cancellationToken: token),
            validate: response =>
            {
                if (!response.Ok || response.Data is not { } data)
                    throw new InvalidOperationException("Blob upload did not return a valid response body.");
                blobId = PipelineArtifactResolver.Id(data, "id", "blob_id", "blobId", "uploaded_blob_id", "uploadedBlobId");
            }, throttle: true).ConfigureAwait(false);
        await InspectAsync(context, blobId, keyRef, fileName, target, kind, null, null).ConfigureAwait(false);
    }

    /// <summary>Acquires and inspects an existing dataset blob without uploading it.</summary>
    /// <param name="context">The current pipeline execution context.</param>
    /// <param name="blobId">The identifier of the artifact blob to download.</param>
    /// <param name="supplied">An optional existing dataset reference.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    internal static Task ExistingAsync(RunContext context, Guid blobId, PipelineDatasetReference? supplied = null) =>
        InspectAsync(context, blobId, supplied?.EncryptionKeyReference ?? context.Options.DatasetInspection.ExistingBlobEncryptionKeyReference
            ?? context.Options.DefaultOutputKeyReference, null, supplied?.TargetColumn, supplied?.DataKind,
            supplied?.FeatureColumns, null, supplied?.FileFormat);

    /// <summary>Downloads and inspects the referenced dataset and records its metadata.</summary>
    /// <param name="context">The current pipeline execution context.</param>
    /// <param name="blobId">The identifier of the artifact blob to download.</param>
    /// <param name="keyRef">The reference used to resolve the encryption key.</param>
    /// <param name="fileName">The name of the requested file in the artifact.</param>
    /// <param name="target">The target column override, if supplied.</param>
    /// <param name="kind">The data kind override, if supplied.</param>
    /// <param name="features">Feature column names, if available.</param>
    /// <param name="targets">Target column names, if available.</param>
    /// <param name="format">The file format override, if supplied.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private static async Task InspectAsync(RunContext context, Guid blobId, string keyRef, string? fileName,
        string? target, PipelineDataKind? kind, IReadOnlyList<string>? features, IReadOnlyList<string>? targets,
        string? format = null)
    {
        if (blobId == Guid.Empty) throw new InvalidOperationException("Dataset blob ID is empty.");
        var download = await context.RunDirectAsync(PipelineOperation.Download, PipelinePartition.Dataset, [blobId],
            token => context.Client.BlobClient.DownloadWithMetadataAsync(context.ModelId, blobId, context.Key(keyRef),
                context.Options.ApiTimeout, token),
            responseProjection: response => new PipelineDatasetDownloadResponse(blobId, fileName ?? response.FileName, response.Bytes.LongLength))
            .ConfigureAwait(false);
        var options = context.Options.DatasetInspection with
        {
            TargetColumn = target ?? context.Options.DatasetInspection.TargetColumn,
            DataKind = kind ?? context.Options.DatasetInspection.DataKind,
            FileFormat = format ?? context.Options.DatasetInspection.FileFormat
        };
        var metadata = await context.RunDirectAsync(PipelineOperation.Inspect, PipelinePartition.Dataset, [blobId],
            token => Task.FromResult(PipelineDatasetInspector.Inspect(download.Bytes, fileName ?? download.FileName,
                options, features, targets, token))).ConfigureAwait(false);
        context.DatasetMetadata = metadata;
        context.Dataset = new PipelineDatasetReference(blobId, metadata.FileFormat, metadata.DataKind,
            metadata.FeatureColumns, metadata.TargetColumn, keyRef);
    }
}
