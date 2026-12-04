using ParallelModel.Sdk.UnitTests.Cache;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers;

internal static class MLDecompositionHelper
{
    internal sealed record ImputedArtifact(string Partition, string ArtifactPath, Guid BlobId)
    {
        public string FileFormat => Path.GetExtension(ArtifactPath).TrimStart('.').ToLowerInvariant();
    }

    internal static async Task<ImputedArtifact> LoadImputedArtifactAsync(
        string datasetName, string selectionName, string impute, string partition,
        string cacheDirectory, string cacheFileName, CancellationToken cancellationToken)
    {
        List<ImputeCacheEntry> entries = await SharedCacheHelper.ReadAsync<List<ImputeCacheEntry>>(
            cacheDirectory, cacheFileName, cancellationToken)
            ?? throw new FileNotFoundException("Run the corresponding Impute tests first.",
                Path.Combine(cacheDirectory, cacheFileName));
        ImputeCacheEntry entry = entries.SingleOrDefault(entry =>
            string.Equals(entry.Dataset, datasetName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(entry.ModelSelection, selectionName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(entry.Algorithm, impute, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(entry.Partition, partition, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"No impute cache entry for {datasetName}/{selectionName}/{impute}/{partition}.");
        ImputeArtifactCacheEntry artifact = entry.Artifacts.SingleOrDefault(artifact =>
            string.Equals(artifact.ArtifactPath, "imputed.csv", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"No imputed.csv for {datasetName}/{selectionName}/{impute}/{partition}.");
        return new ImputedArtifact(entry.Partition, artifact.ArtifactPath, artifact.BlobId);
    }

    internal static IReadOnlyList<string> GetArtifactPaths(JsonElement result)
    {
        // The old Decomposition test explicitly required result.json and used the result manifest.
        return new[] { "result.json" }.Concat(FindArtifactPaths(result))
            .Distinct(StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<string> FindArtifactPaths(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if ((property.NameEquals("artifact_files") || property.NameEquals("ArtifactFiles")) &&
                    property.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement item in property.Value.EnumerateArray())
                        if (item.ValueKind == JsonValueKind.String && item.GetString() is string path &&
                            !string.IsNullOrWhiteSpace(path))
                            yield return path;
                }
                else
                    foreach (string path in FindArtifactPaths(property.Value))
                        yield return path;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (JsonElement item in element.EnumerateArray())
                foreach (string path in FindArtifactPaths(item))
                    yield return path;
    }
}
