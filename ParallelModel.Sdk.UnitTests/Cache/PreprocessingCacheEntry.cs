namespace ParallelModel.Sdk.UnitTests.Cache;

public sealed record PreprocessingCacheEntry(
    string Dataset,
    string ModelSelection,
    string Impute,
    string Algorithm,
    string Partition,
    Guid InputBlobId,
    Guid JobId,
    string RunId,
    IReadOnlyList<PreprocessingArtifactCacheEntry> Artifacts)
{
    public const string TextFileName = "ml.preprocessing.text.json";
    public const string NumericalFileName = "ml.preprocessing.numerical.json";
}

public sealed record PreprocessingArtifactCacheEntry(string ArtifactPath, Guid BlobId);
