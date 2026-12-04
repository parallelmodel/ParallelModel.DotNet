namespace ParallelModel.Sdk.UnitTests.Cache;

public sealed record FeatureExtractionCacheEntry(
    string Dataset,
    string TextColumn,
    string Algorithm,
    Guid ModelId,
    Guid InputBlobId,
    Guid JobId,
    string RunId,
    IReadOnlyList<FeatureExtractionArtifactCacheEntry> Artifacts)
{
    public const string FileName = "ml.featureextraction.text.json";
}

public sealed record FeatureExtractionArtifactCacheEntry(string ArtifactPath, Guid BlobId);
