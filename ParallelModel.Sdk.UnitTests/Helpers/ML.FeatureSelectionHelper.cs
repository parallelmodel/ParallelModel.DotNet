using Microsoft.VisualBasic.FileIO;
using ParallelModel.Sdk.ML.FeatureSelection.Models;
using ParallelModel.Sdk.UnitTests.Cache;
using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers;

internal static class MLFeatureSelectionHelper
{
    internal sealed record PreparedDataset(Guid InputBlobId, string[] FeatureColumns, string TargetColumn, bool IsRegression);
    internal sealed record PartitionInput(string Partition, PreparedDataset Dataset);
    internal sealed record TransformedTable(string Partition, Guid JobId, Guid BlobId);

    internal static async Task<IReadOnlyList<TransformedTable>> LoadTablesAsync(string cacheDirectory,
        string dataset, string selection, string impute, string preprocessing, CancellationToken token)
    {
        string fileName = PreprocessingCacheEntry.NumericalFileName;
        List<PreprocessingCacheEntry> records = await SharedCacheHelper.ReadAsync<List<PreprocessingCacheEntry>>(
            cacheDirectory, fileName, token) ?? throw new FileNotFoundException("Run numerical preprocessing first.",
                Path.Combine(cacheDirectory, fileName));
        List<TransformedTable> tables = new();
        foreach (string partition in new[] { "train", "test" })
        {
            string identity = $"{dataset}/{selection}/{impute}/{preprocessing}/{partition}";
            PreprocessingCacheEntry entry = records.SingleOrDefault(record =>
                Equal(record.Dataset, dataset) && Equal(record.ModelSelection, selection) &&
                Equal(record.Impute, impute) && Equal(record.Algorithm, preprocessing) && Equal(record.Partition, partition))
                ?? throw new InvalidOperationException($"Missing {identity} in {fileName}.");
            PreprocessingArtifactCacheEntry artifact = entry.Artifacts.SingleOrDefault(item =>
                Equal(Path.GetFileName(item.ArtifactPath.Replace('\\', '/')), "transformed.csv"))
                ?? throw new InvalidOperationException($"Missing transformed.csv for {identity}.");
            if (artifact.BlobId == Guid.Empty || entry.JobId == Guid.Empty)
                throw new InvalidOperationException($"Missing preprocessing job or blob ID for {identity}.");
            tables.Add(new(partition, entry.JobId, artifact.BlobId));
        }
        return tables;
    }

    internal static PreparedDataset ReadHeader(byte[] bytes, TransformedTable table, bool isRegression)
    {
        using MemoryStream stream = new(bytes, writable: false);
        using TextFieldParser parser = new(stream, Encoding.UTF8) { HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = false };
        parser.SetDelimiters(",");
        string[] headers = parser.ReadFields() ?? throw new FormatException($"Missing header in {table.Partition} blob {table.BlobId}.");
        string target = headers.FirstOrDefault(header => Equal(header, "target") || Equal(header, "label"))
            ?? throw new FormatException($"Missing target/label in {table.Partition} transformed.csv ({table.BlobId}).");
        string[] features = headers.Where(header => !Equal(header, target) && !Equal(header, "index") &&
            !Equal(header, "row_index") && !Equal(header, "partition") &&
            !header.StartsWith("Unnamed:", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (features.Length == 0)
            throw new FormatException($"No feature columns in {table.Partition} transformed.csv ({table.BlobId}).");
        return new(table.BlobId, features, target, isRegression);
    }

    private static bool Equal(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    internal static IReadOnlyList<string> GetArtifactPaths(ParallelModelFeatureSelectionResultResponseModel result) =>
        FindArtifactPaths(JsonSerializer.SerializeToElement(result, result.GetType())).Distinct(StringComparer.Ordinal).ToArray();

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
