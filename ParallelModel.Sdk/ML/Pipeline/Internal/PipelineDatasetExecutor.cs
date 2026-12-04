using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.ML.Pipeline.Models;

namespace ParallelModel.Sdk.ML.Pipeline.Internal;

internal static class PipelineDatasetExecutor
{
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

    internal static Task ExistingAsync(RunContext context, Guid blobId, PipelineDatasetReference? supplied = null) =>
        InspectAsync(context, blobId, supplied?.EncryptionKeyReference ?? context.Options.DatasetInspection.ExistingBlobEncryptionKeyReference
            ?? context.Options.DefaultOutputKeyReference, null, supplied?.TargetColumn, supplied?.DataKind,
            supplied?.FeatureColumns, null, supplied?.FileFormat);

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
