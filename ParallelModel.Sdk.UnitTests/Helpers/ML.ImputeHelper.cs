using ParallelModel.Sdk.ML.Impute.Models;
using ParallelModel.Sdk.UnitTests.Cache;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers;

internal static class MLImputeHelper
{
    internal sealed record SelectionArtifact(string Partition, string ArtifactPath, Guid BlobId)
    {
        public string FileFormat => Path.GetExtension(ArtifactPath).TrimStart('.').ToLowerInvariant();
    }

    internal static async Task<IReadOnlyList<SelectionArtifact>> LoadSelectionAsync(
        string datasetName, string selectionName, Guid datasetBlobId, string cacheDirectory,
        CancellationToken cancellationToken)
    {
        List<ModelSelectionCacheEntry> entries = await SharedCacheHelper.ReadAsync<List<ModelSelectionCacheEntry>>(
            cacheDirectory, ModelSelectionCacheEntry.FileName, cancellationToken)
            ?? throw new FileNotFoundException("Run the ModelSelection tests first.",
                Path.Combine(cacheDirectory, ModelSelectionCacheEntry.FileName));
        ModelSelectionCacheEntry selection = entries.Single(entry =>
            string.Equals(entry.Dataset, datasetName, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(entry.Algorithm, selectionName, StringComparison.OrdinalIgnoreCase) &&
            entry.InputBlobId == datasetBlobId);

        // Select the actual split tables, not train_indices.csv, test_indices.csv, or fold assignments.
        return new[] { "train", "test" }.Select(partition =>
        {
            ModelSelectionArtifactCacheEntry artifact = selection.Artifacts.Single(artifact =>
                string.Equals(artifact.ArtifactPath, $"{partition}.csv", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(artifact.ArtifactPath, $"{partition}.tsv", StringComparison.OrdinalIgnoreCase));
            return new SelectionArtifact(partition, artifact.ArtifactPath, artifact.BlobId);
        }).ToArray();
    }

    internal static IReadOnlyList<string> GetArtifactPaths(ParallelModelImputeResultResponseModel result)
    {
        // Impute result uses JSON extension data in the supplied test; do not assume a typed ArtifactFiles property.
        JsonElement root = JsonSerializer.SerializeToElement(result, result.GetType());
        return FindArtifactPaths(root).Distinct(StringComparer.Ordinal).ToList();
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
