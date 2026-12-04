namespace ParallelModel.Sdk.UnitTests.Cache;

public sealed record ImputeCacheEntry(
    string Dataset,
    string ModelSelection,
    string Algorithm,
    string Partition,
    Guid InputBlobId,
    Guid JobId,
    string RunId,
    IReadOnlyList<ImputeArtifactCacheEntry> Artifacts)
{
    public const string TextFileName = "ml.impute.text.json";
    public const string NumericalFileName = "ml.impute.numerical.json";
}

public sealed record ImputeArtifactCacheEntry(string ArtifactPath, Guid BlobId);
