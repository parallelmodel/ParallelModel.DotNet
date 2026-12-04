using ParallelModel.Sdk.UnitTests.Cache;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers;

internal static class MLClusterHelper
{
    internal sealed record TransformedInput(string Partition, Guid JobId, Guid BlobId, string RunId);

    internal static async Task<(TransformedInput Train, TransformedInput? Test)> LoadInputsAsync(
        string cacheDirectory, string dataset, string selection, string impute, string preprocessing,
        bool requiresTest, CancellationToken cancellationToken)
    {
        const string fileName = PreprocessingCacheEntry.TextFileName;
        List<PreprocessingCacheEntry> entries = await SharedCacheHelper.ReadAsync<List<PreprocessingCacheEntry>>(
            cacheDirectory, fileName, cancellationToken) ?? throw new FileNotFoundException(
                "Run text preprocessing first.", Path.Combine(cacheDirectory, fileName));

        TransformedInput Find(string partition)
        {
            string identity = $"{dataset}/{selection}/{impute}/{preprocessing}/{partition}";
            PreprocessingCacheEntry entry = entries.SingleOrDefault(item => Same(item.Dataset, dataset) &&
                Same(item.ModelSelection, selection) && Same(item.Impute, impute) &&
                Same(item.Algorithm, preprocessing) && Same(item.Partition, partition))
                ?? throw new InvalidOperationException($"Missing {identity} in {fileName}.");
            PreprocessingArtifactCacheEntry artifact = entry.Artifacts.SingleOrDefault(item =>
                Same(Path.GetFileName(item.ArtifactPath.Replace('\\', '/')), "transformed.csv"))
                ?? throw new InvalidOperationException($"Missing transformed.csv for {identity}.");
            if (entry.JobId == Guid.Empty || artifact.BlobId == Guid.Empty)
                throw new InvalidOperationException($"Missing job or artifact blob ID for {identity}.");
            return new(partition, entry.JobId, artifact.BlobId, entry.RunId);
        }

        TransformedInput train = Find("train");
        TransformedInput? test = requiresTest ? Find("test") : null;
        if (test is not null && (train.BlobId == test.BlobId || !Same(train.RunId, test.RunId)))
            throw new InvalidOperationException("Train and test must be distinct transformed blobs from the same preprocessing run.");
        return (train, test);
    }

    private static bool Same(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    internal static JsonElement RequiredProperty(JsonElement element, params string[] names)
    {
        foreach (JsonProperty property in element.EnumerateObject())
            if (names.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
                return property.Value;
        throw new FormatException($"Missing {names[0]} in the saved Cluster response.");
    }

    internal static IEnumerable<string> ArtifactPaths(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, "artifact_files", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(property.Name, "artifactFiles", StringComparison.OrdinalIgnoreCase))
                {
                    if (property.Value.ValueKind == JsonValueKind.Array)
                        foreach (JsonElement item in property.Value.EnumerateArray())
                            if (item.ValueKind == JsonValueKind.String && item.GetString() is string path &&
                                !string.IsNullOrWhiteSpace(path))
                                yield return path;
                }
                else
                    foreach (string path in ArtifactPaths(property.Value))
                        yield return path;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (JsonElement item in element.EnumerateArray())
                foreach (string path in ArtifactPaths(item))
                    yield return path;
    }
}
