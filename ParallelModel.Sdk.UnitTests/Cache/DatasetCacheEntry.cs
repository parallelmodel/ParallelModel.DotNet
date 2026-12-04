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
