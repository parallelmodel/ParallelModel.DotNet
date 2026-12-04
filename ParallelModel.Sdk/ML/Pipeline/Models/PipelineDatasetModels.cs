namespace ParallelModel.Sdk.ML.Pipeline.Models;

/// <summary>Schema overrides for dataset inspection. Target is required when generation metadata cannot identify it.</summary>
public sealed record PipelineDatasetInspectionOptions
{
    public string? TargetColumn { get; init; }
    public string? FileFormat { get; init; }
    public PipelineDataKind? DataKind { get; init; }
    public string? ExistingBlobEncryptionKeyReference { get; init; }
    public IReadOnlyList<string> ExcludedColumns { get; init; } = Array.Empty<string>();
}

public sealed record PipelineDatasetMetadata(string? FileName, string? FileExtension, string FileFormat,
    PipelineDataKind DataKind, IReadOnlyList<string> Columns, IReadOnlyList<string> FeatureColumns,
    string? TargetColumn, IReadOnlyDictionary<string, string> ColumnDataTypes,
    long RowCount, int ColumnCount, long FileSizeBytes);

// Download events intentionally contain metadata, not the downloaded contents.
public sealed record PipelineDatasetDownloadResponse(Guid BlobId, string? FileName, long FileSizeBytes);
