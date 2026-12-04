using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.UnitTests.Cache;

public sealed record ModelSelectionCacheEntry(
    [property: JsonPropertyName("dataset")] string Dataset,
    [property: JsonPropertyName("algorithm")] string Algorithm,
    [property: JsonPropertyName("inputBlobId")] Guid InputBlobId,
    [property: JsonPropertyName("artifacts")] IReadOnlyList<ModelSelectionArtifactCacheEntry> Artifacts)
{
    public const string FileName = "ml.modelselection.json";
}

public sealed record ModelSelectionArtifactCacheEntry(
    [property: JsonPropertyName("artifactPath")] string ArtifactPath,
    [property: JsonPropertyName("blobId")] Guid BlobId);
