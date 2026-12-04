using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.UnitTests.Cache;

// Preserve the existing ml.svm.json keys and per-partition artifact rows.
internal sealed record SvmCacheEntry(
    string Dataset, string Modelselection, string Impute, string Preprocessing,
    string Svmalgo, string Partition, Guid BlobId, string ArtifactPath, Guid InputBlobId,
    Guid PreprocessingBlobId, Guid? ImputedBlobId,
    Guid TrainBlobId, Guid TestBlobId, Guid JobId, string? RunId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Featureextrac = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? FeatureSelectionBlobId = null)
{
    public const string FileName = "ml.svm.json";

    public bool Matches(string dataset, string selection, string impute, string preprocessing,
        string algorithm) =>
        string.Equals(Dataset, dataset, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Modelselection, selection, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Impute, impute, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Preprocessing, preprocessing, StringComparison.OrdinalIgnoreCase) &&
        Featureextrac is null && FeatureSelectionBlobId is null &&
        string.Equals(Svmalgo, algorithm, StringComparison.OrdinalIgnoreCase);
}
