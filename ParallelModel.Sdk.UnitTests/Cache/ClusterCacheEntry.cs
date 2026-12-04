namespace ParallelModel.Sdk.UnitTests.Cache;

internal sealed record ClusterCacheEntry(
    string Dataset, string Modelselection, string Impute, string Preprocessing,
    string Clusteralgo, string Partition, Guid BlobId, string ArtifactPath,
    Guid InputBlobId, Guid TrainBlobId, Guid? TestBlobId, Guid JobId, string? RunId = null)
{
    public const string FileName = "ml.cluster.json";

    public bool Matches(string dataset, string selection, string impute, string preprocessing,
        string algorithm) =>
        string.Equals(Dataset, dataset, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Modelselection, selection, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Impute, impute, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Preprocessing, preprocessing, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(Clusteralgo, algorithm, StringComparison.OrdinalIgnoreCase);
}
