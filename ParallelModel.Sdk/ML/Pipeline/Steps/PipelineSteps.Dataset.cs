using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.ML.Pipeline.Internal;
using ParallelModel.Sdk.ML.Pipeline.Models;

namespace ParallelModel.Sdk.ML.Pipeline;

/// <summary>Provides factory methods for creating machine learning pipeline steps.</summary>
public static partial class PipelineSteps
{
    /// <summary>Creates a pipeline step that generates and inspects a dataset.</summary>
    /// <typeparam name="TAlgorithmParams">The type of the dataset algorithm parameters.</typeparam>
    /// <param name="packageType">The dataset package identifier.</param>
    /// <param name="algorithmType">The dataset algorithm identifier.</param>
    /// <param name="algorithmParams">The parameters supplied to the dataset algorithm.</param>
    /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
    /// <param name="targetColumn">The target column override, if supplied.</param>
    /// <param name="dataKind">The data kind override, if supplied.</param>
    /// <param name="artifactPath">The requested artifact path, if supplied.</param>
    /// <returns>The configured pipeline step.</returns>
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

    /// <summary>Creates a pipeline step that generates and inspects a dataset.</summary>
    /// <typeparam name="TAlgorithmParams">The type of the dataset algorithm parameters.</typeparam>
    /// <param name="algorithmType">The dataset algorithm identifier.</param>
    /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
    /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
    /// <param name="targetColumn">The target column override, if supplied.</param>
    /// <param name="dataKind">The data kind override, if supplied.</param>
    /// <param name="artifactPath">The requested artifact path, if supplied.</param>
    /// <returns>The configured pipeline step.</returns>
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

    /// <summary>Creates a pipeline step that uploads and inspects a local dataset file.</summary>
    /// <param name="filePath">The path of the file to extract from the dataset artifact.</param>
    /// <param name="targetColumn">The target column override, if supplied.</param>
    /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
    /// <param name="dataKind">The data kind override, if supplied.</param>
    /// <returns>The configured pipeline step.</returns>
    public static IPipelineStep DatasetUpload(string filePath, string? targetColumn = null,
        PipelineCallbacks? callbacks = null, PipelineDataKind? dataKind = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        string path = Path.GetFullPath(filePath);
        return new StepDescriptor("Dataset", "Upload", PipelineStepKind.Dataset, callbacks,
            context => PipelineDatasetExecutor.UploadAsync(context, path, targetColumn, dataKind));
    }

    /// <summary>Creates a pipeline step that uses and inspects an existing dataset blob.</summary>
    /// <param name="blobId">The identifier of the artifact blob to download.</param>
    /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
    /// <returns>The configured pipeline step.</returns>
    public static IPipelineStep DatasetExisting(Guid blobId, PipelineCallbacks? callbacks = null)
    {
        if (blobId == Guid.Empty) throw new ArgumentException("Blob ID must not be empty.", nameof(blobId));
        return new StepDescriptor("Dataset", "Existing", PipelineStepKind.Dataset, callbacks,
            context => PipelineDatasetExecutor.ExistingAsync(context, blobId));
    }

    // Compatibility with the original Create(PipelineInput, ...) overload: re-inspect its existing blob.
    /// <summary>Creates a pipeline step that uses and inspects an existing dataset blob.</summary>
    /// <param name="dataset">The existing dataset reference.</param>
    /// <returns>The configured pipeline step.</returns>
    internal static IPipelineStep DatasetExisting(PipelineDatasetReference dataset) =>
        new StepDescriptor("Dataset", "Existing", PipelineStepKind.Dataset, null,
            context => PipelineDatasetExecutor.ExistingAsync(context, dataset.BlobId, dataset));
}
