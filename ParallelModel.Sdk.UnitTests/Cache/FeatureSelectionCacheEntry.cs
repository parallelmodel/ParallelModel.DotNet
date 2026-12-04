using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.UnitTests.Cache;

// Keep one row per artifact for existing training-test cache readers.
public sealed record FeatureSelectionCacheEntry(string Dataset,
    [property: JsonPropertyName("modelselection")] string ModelSelection,
    string Impute, string Preprocessing, string Algorithm, string Partition,
    Guid BlobId, string ArtifactPath, Guid InputBlobId, Guid? JobId = null, string? RunId = null)
{
    public const string FileName = "ml.featureselection.json";

    public bool Matches(string dataset, string selection, string impute, string preprocessing, string algorithm) =>
        string.Equals(Dataset, dataset, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(ModelSelection, selection, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Impute, impute, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Preprocessing, preprocessing, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Algorithm, algorithm, StringComparison.OrdinalIgnoreCase);
}
