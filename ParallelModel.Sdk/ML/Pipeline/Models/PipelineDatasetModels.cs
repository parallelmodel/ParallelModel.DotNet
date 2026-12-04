namespace ParallelModel.Sdk.ML.Pipeline.Models;

/// <summary>Schema overrides for dataset inspection. Target is required when generation metadata cannot identify it.</summary>
public sealed record PipelineDatasetInspectionOptions
{
    /// <summary>Gets or sets the name of the target column used for supervised learning.</summary>
    public string? TargetColumn { get; init; }
    /// <summary>Gets or sets the format of the input or reported dataset file.</summary>
    public string? FileFormat { get; init; }
    /// <summary>Gets or sets the classification of the dataset or feature data.</summary>
    public PipelineDataKind? DataKind { get; init; }
    /// <summary>Gets or sets the encryption key reference for an existing dataset blob.</summary>
    public string? ExistingBlobEncryptionKeyReference { get; init; }
    /// <summary>Gets or sets the names of columns excluded from the feature set during inspection.</summary>
    public IReadOnlyList<string> ExcludedColumns { get; init; } = Array.Empty<string>();
}

/// <summary>Contains file metadata and the inspected dataset schema.</summary>
/// <param name="FileName">The name of the associated file.</param>
/// <param name="FileExtension">The detected extension of the dataset filename.</param>
/// <param name="FileFormat">The format of the input or reported dataset file.</param>
/// <param name="DataKind">The classification of the dataset or feature data.</param>
/// <param name="Columns">The column names detected in the dataset.</param>
/// <param name="FeatureColumns">The names of columns used as input features.</param>
/// <param name="TargetColumn">The name of the target column used for supervised learning.</param>
/// <param name="ColumnDataTypes">The detected data types keyed by column name.</param>
/// <param name="RowCount">The number of dataset rows.</param>
/// <param name="ColumnCount">The number of dataset columns.</param>
/// <param name="FileSizeBytes">The size of the dataset file in bytes.</param>
public sealed record PipelineDatasetMetadata(string? FileName, string? FileExtension, string FileFormat,
    PipelineDataKind DataKind, IReadOnlyList<string> Columns, IReadOnlyList<string> FeatureColumns,
    string? TargetColumn, IReadOnlyDictionary<string, string> ColumnDataTypes,
    long RowCount, int ColumnCount, long FileSizeBytes);

// Download events intentionally contain metadata, not the downloaded contents.
/// <summary>Contains metadata for a dataset download without the file contents.</summary>
/// <param name="BlobId">The identifier of the associated blob.</param>
/// <param name="FileName">The name of the associated file.</param>
/// <param name="FileSizeBytes">The size of the dataset file in bytes.</param>
public sealed record PipelineDatasetDownloadResponse(Guid BlobId, string? FileName, long FileSizeBytes);
