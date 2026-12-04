using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.UnitTests.Cache;

// Direct-preprocessing rows coexist with legacy feature-selection rows in ml.randomprojection.json.
internal sealed record RandomProjectionCacheEntry(
    string Dataset, string Modelselection, string Impute, string Preprocessing,
    string Randomprojectionalgo, string Partition, Guid BlobId, string ArtifactPath, Guid InputBlobId,
    Guid PreprocessingBlobId, Guid? ImputedBlobId,
    Guid TrainBlobId, Guid JobId, string? RunId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Featureextrac = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? FeatureSelectionBlobId = null)
{
    public const string FileName = "ml.randomprojection.json";

    public bool Matches(string dataset, string selection, string impute, string preprocessing,
        string algorithm) =>
        string.Equals(Dataset, dataset, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Modelselection, selection, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Impute, impute, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Preprocessing, preprocessing, StringComparison.OrdinalIgnoreCase) &&
        Featureextrac is null && FeatureSelectionBlobId is null &&
        string.Equals(Randomprojectionalgo, algorithm, StringComparison.OrdinalIgnoreCase);
}
