using Microsoft.VisualBasic.FileIO;
using ParallelModel.Sdk.UnitTests.Cache;
using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers;

internal static class MLEnsembleHelper
{
    internal sealed record TransformedInput(string Partition, Guid JobId, Guid BlobId, Guid ImputedBlobId, string RunId);

    internal static async Task<(TransformedInput Train, TransformedInput Test)> LoadInputsAsync(
        string cacheDirectory, string dataset, string selection, string impute, string preprocessing, CancellationToken token)
    {
        const string fileName = PreprocessingCacheEntry.NumericalFileName;
        List<PreprocessingCacheEntry> entries = await SharedCacheHelper.ReadAsync<List<PreprocessingCacheEntry>>(
            cacheDirectory, fileName, token) ?? throw new FileNotFoundException("Run numerical preprocessing first.",
                Path.Combine(cacheDirectory, fileName));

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
            return new(partition, entry.JobId, artifact.BlobId, entry.InputBlobId, entry.RunId);
        }

        TransformedInput train = Find("train");
        TransformedInput test = Find("test");
        if (!Same(train.RunId, test.RunId))
            throw new InvalidOperationException("The transformed train and test artifacts belong to different runs.");
        return (train, test);
    }

    private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    internal static string[] ReadHeader(byte[] bytes, string partition)
    {
        using MemoryStream stream = new(bytes, writable: false);
        using TextFieldParser parser = new(stream, Encoding.UTF8) { TrimWhiteSpace = false };
        parser.SetDelimiters(",");
        return parser.ReadFields() ?? throw new FormatException($"Missing header in {partition} transformed.csv.");
    }

    internal static (string[] Features, string? Target) ResolveColumns(string[] train, string[] test, bool requiresTarget,
        bool requiresSampleWeight, string sampleWeightColumn)
    {
        string[] common = train.Intersect(test, StringComparer.Ordinal).ToArray();
        bool IsTarget(string column) => column.Equals("target", StringComparison.OrdinalIgnoreCase)
            || column.Equals("label", StringComparison.OrdinalIgnoreCase);
        string? target = requiresTarget ? common.FirstOrDefault(IsTarget) : null;
        if (requiresTarget && target is null)
            throw new FormatException("This Ensemble request requires the same target or label column in both transformed CSVs.");

        if (requiresSampleWeight && !common.Contains(sampleWeightColumn, StringComparer.Ordinal))
            throw new FormatException($"Weighted RandomForestClassifier requires '{sampleWeightColumn}' in both transformed CSVs. Supply real non-negative sample weights; do not fabricate them.");

        string[] features = common.Where(column => !IsTarget(column) &&
            !string.Equals(column, sampleWeightColumn, StringComparison.OrdinalIgnoreCase) &&
            column.ToLowerInvariant() is not ("partition" or "row_index" or "index") &&
            !string.IsNullOrWhiteSpace(column) && !column.StartsWith("Unnamed:", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (features.Length == 0)
            throw new FormatException("Ensemble requires at least one common feature in the transformed CSVs.");
        return (features, target);
    }

    internal static JsonElement RequiredProperty(JsonElement element, params string[] names)
    {
        foreach (JsonProperty property in element.EnumerateObject())
            if (names.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
                return property.Value;
        throw new FormatException($"Missing {names[0]} in the saved Ensemble response.");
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
