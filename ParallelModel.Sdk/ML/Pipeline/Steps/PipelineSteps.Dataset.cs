using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.ML.Pipeline.Internal;
using ParallelModel.Sdk.ML.Pipeline.Models;

namespace ParallelModel.Sdk.ML.Pipeline;

public static partial class PipelineSteps
{
    public static IPipelineStep DatasetGenerate<TAlgorithmParams>(string packageType, string algorithmType,
        TAlgorithmParams algorithmParams, PipelineCallbacks? callbacks = null,
        string? targetColumn = null, PipelineDataKind? dataKind = null, string? artifactPath = null)
        where TAlgorithmParams : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageType);
        ArgumentException.ThrowIfNullOrWhiteSpace(algorithmType);
        ArgumentNullException.ThrowIfNull(algorithmParams);
        // Snapshot parameters at configuration, so a later mutation cannot affect a run.
        var parameters = System.Text.Json.JsonSerializer.SerializeToElement(algorithmParams);
        return new StepDescriptor("Dataset", algorithmType, PipelineStepKind.Dataset, callbacks, async context =>
        {
            var request = new ParallelModelDatasetSendRequestModel<TAlgorithmParams>
            {
                Input = new() { PackageType = packageType, AlgorithmType = algorithmType,
                    AlgorithmParams = System.Text.Json.JsonSerializer.Deserialize<TAlgorithmParams>(parameters) },
                Output = new() { Name = context.OutputName(PipelinePartition.Dataset), RecordType = "Generic",
                    AccessTier = "Hot", Tags = ["datasets", "pipeline", algorithmType] },
                RequestTimeoutSeconds = 300
            };
            await PipelineDatasetExecutor.GenerateAsync(context, request, targetColumn, dataKind, artifactPath).ConfigureAwait(false);
        });
    }

    public static IPipelineStep DatasetGenerate<TAlgorithmParams>(string algorithmType,
        Func<string, ParallelModelDatasetSendRequestModel<TAlgorithmParams>> createRequest,
        PipelineCallbacks? callbacks = null, string? targetColumn = null,
        PipelineDataKind? dataKind = null, string? artifactPath = null) where TAlgorithmParams : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(algorithmType);
        ArgumentNullException.ThrowIfNull(createRequest);
        return new StepDescriptor("Dataset", algorithmType, PipelineStepKind.Dataset, callbacks, async context =>
        {
            var request = createRequest(context.OutputName(PipelinePartition.Dataset))
                ?? throw new InvalidOperationException("Dataset request factory returned null.");
            await PipelineDatasetExecutor.GenerateAsync(context, request, targetColumn, dataKind, artifactPath).ConfigureAwait(false);
        });
    }

    public static IPipelineStep DatasetUpload(string filePath, string? targetColumn = null,
        PipelineCallbacks? callbacks = null, PipelineDataKind? dataKind = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        string path = Path.GetFullPath(filePath);
        return new StepDescriptor("Dataset", "Upload", PipelineStepKind.Dataset, callbacks,
            context => PipelineDatasetExecutor.UploadAsync(context, path, targetColumn, dataKind));
    }

    public static IPipelineStep DatasetExisting(Guid blobId, PipelineCallbacks? callbacks = null)
    {
        if (blobId == Guid.Empty) throw new ArgumentException("Blob ID must not be empty.", nameof(blobId));
        return new StepDescriptor("Dataset", "Existing", PipelineStepKind.Dataset, callbacks,
            context => PipelineDatasetExecutor.ExistingAsync(context, blobId));
    }

    // Compatibility with the original Create(PipelineInput, ...) overload: re-inspect its existing blob.
    internal static IPipelineStep DatasetExisting(PipelineDatasetReference dataset) =>
        new StepDescriptor("Dataset", "Existing", PipelineStepKind.Dataset, null,
            context => PipelineDatasetExecutor.ExistingAsync(context, dataset.BlobId, dataset));
}
