namespace ParallelModel.Sdk.UnitTests.Cache;

public sealed record DecompositionCacheEntry(
    string Dataset,
    string ModelSelection,
    string Impute,
    string Algorithm,
    string Partition,
    Guid InputBlobId,
    Guid JobId,
    string RunId,
    IReadOnlyList<DecompositionArtifactCacheEntry> Artifacts)
{
    public const string TextFileName = "ml.decomposition.text.json";
    public const string NumericalFileName = "ml.decomposition.numerical.json";
}

public sealed record DecompositionArtifactCacheEntry(string ArtifactPath, Guid BlobId);
