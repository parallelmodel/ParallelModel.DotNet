using Microsoft.VisualBasic.FileIO;
using ParallelModel.Sdk.UnitTests.Cache;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers;

internal static class MLPreprocessingHelper
{
    internal sealed record ImputedArtifact(string Partition, string ArtifactPath, Guid BlobId)
    {
        public string FileFormat => Path.GetExtension(ArtifactPath).TrimStart('.').ToLowerInvariant();
    }

    internal sealed record PreprocessingInput(
        Guid BlobId, string ArtifactPath, string FileFormat, string TargetColumn,
        IReadOnlyList<string> NumericColumns, IReadOnlyList<string> NonNegativeColumns,
        IReadOnlyList<string> VaryingColumns, IReadOnlyList<string> DiscreteColumns,
        IReadOnlyList<int> TargetClasses, int RowCount);

    // Read both partitions from one grouped cache snapshot, rather than the obsolete flat schema.
    internal static async Task<IReadOnlyList<ImputedArtifact>> LoadImputedPairAsync(
        string datasetName, string selectionName, string impute, string cacheDirectory,
        string cacheFileName, CancellationToken cancellationToken)
    {
        List<ImputeCacheEntry> entries = await SharedCacheHelper.ReadAsync<List<ImputeCacheEntry>>(
            cacheDirectory, cacheFileName, cancellationToken)
            ?? throw new FileNotFoundException("Run the corresponding Impute tests first.",
                Path.Combine(cacheDirectory, cacheFileName));
        return new[] { "train", "test" }.Select(partition =>
        {
            ImputeCacheEntry entry = entries.SingleOrDefault(entry =>
                Same(entry.Dataset, datasetName) && Same(entry.ModelSelection, selectionName) &&
                Same(entry.Algorithm, impute) && Same(entry.Partition, partition))
                ?? throw new InvalidOperationException($"No Impute cache entry for {datasetName}/{selectionName}/{impute}/{partition}.");
            ImputeArtifactCacheEntry artifact = entry.Artifacts.SingleOrDefault(artifact =>
                Same(artifact.ArtifactPath, "imputed.csv"))
                ?? throw new InvalidOperationException($"No imputed.csv for {datasetName}/{selectionName}/{impute}/{partition}.");
            if (artifact.BlobId == Guid.Empty)
                throw new InvalidOperationException($"Missing imputed.csv blob ID for {datasetName}/{selectionName}/{impute}/{partition}.");
            return new ImputedArtifact(entry.Partition, artifact.ArtifactPath, artifact.BlobId);
        }).ToArray();
    }

    // Extract only the metadata needed by the existing request definitions.
    // No partition-label checks, target verification, row filtering or CSV rewriting.
    internal static PreprocessingInput ReadInput(ImputedArtifact artifact, byte[] bytes,
        bool classification, bool textInput)
    {
        using MemoryStream stream = new(bytes);
        using TextFieldParser parser = new(stream, Encoding.UTF8, detectEncoding: true);
        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;
        string[] headers = parser.ReadFields() ?? throw new FormatException("Missing imputed.csv header.");
        int targetIndex = Array.FindIndex(headers, column => Same(column, "target"));
        if (targetIndex < 0)
            targetIndex = Array.FindIndex(headers, column => Same(column, "label"));
        if (targetIndex < 0)
            throw new InvalidOperationException($"No target or label column in {artifact.Partition} imputed.csv.");
        string targetColumn = headers[targetIndex];
        List<string[]> rows = new();
        while (!parser.EndOfData)
        {
            string[]? fields = parser.ReadFields();
            if (fields is not null)
                rows.Add(fields);
        }

        List<string> numericColumns = new();
        List<string> nonNegativeColumns = new();
        List<string> varyingColumns = new();
        List<string> discreteColumns = new();
        if (!textInput)
        {
            for (int columnIndex = 0; columnIndex < headers.Length; columnIndex++)
            {
                string column = headers[columnIndex];
                if (columnIndex == targetIndex || Same(column, "partition") || Same(column, "row_index") ||
                    column.StartsWith("Unnamed:", StringComparison.OrdinalIgnoreCase))
                    continue;
                List<double> values = new();
                foreach (string[] row in rows)
                {
                    if (columnIndex >= row.Length || !TryReadNumber(row[columnIndex], out double value))
                        break;
                    values.Add(value);
                }
                if (values.Count == 0 || values.Count != rows.Count)
                    continue;
                numericColumns.Add(column);
                if (values.All(value => value >= 0))
                    nonNegativeColumns.Add(column);
                if (values.Distinct().Take(2).Count() >= 2)
                    varyingColumns.Add(column);
                if (values.All(value => value == Math.Truncate(value) && value >= int.MinValue && value <= int.MaxValue) &&
                    values.Distinct().Take(11).Count() <= 10)
                    discreteColumns.Add(column);
            }
        }
        List<int> targetClasses = new();
        if (classification)
        {
            foreach (string[] row in rows)
            {
                if (targetIndex >= row.Length || !TryReadNumber(row[targetIndex], out double label) ||
                    label != Math.Truncate(label) || label < int.MinValue || label > int.MaxValue)
                    throw new FormatException($"Cannot construct label_binarize classes from {artifact.Partition} target column '{targetColumn}'.");
                targetClasses.Add((int)label);
            }
        }
        return new PreprocessingInput(artifact.BlobId, artifact.ArtifactPath, artifact.FileFormat,
            targetColumn, numericColumns, nonNegativeColumns, varyingColumns, discreteColumns,
            targetClasses.Distinct().OrderBy(label => label).ToArray(), rows.Count);
    }

    internal static (PreprocessingInput Train, PreprocessingInput Test) AlignRequestMetadata(
        PreprocessingInput train, PreprocessingInput test)
    {
        string[] numeric = train.NumericColumns.Intersect(test.NumericColumns, StringComparer.Ordinal).ToArray();
        string[] positive = train.NonNegativeColumns.Intersect(test.NonNegativeColumns, StringComparer.Ordinal).ToArray();
        string[] changing = train.VaryingColumns.Intersect(numeric, StringComparer.Ordinal).ToArray();
        string[] discrete = train.DiscreteColumns.Intersect(test.DiscreteColumns, StringComparer.Ordinal).ToArray();
        return (train with { NumericColumns = numeric, NonNegativeColumns = positive,
                    VaryingColumns = changing, DiscreteColumns = discrete },
                test with { NumericColumns = numeric, NonNegativeColumns = positive,
                    VaryingColumns = changing, DiscreteColumns = discrete, TargetClasses = train.TargetClasses });
    }

    internal static string GetJobStatus(object status)
    {
        JsonElement root = JsonSerializer.SerializeToElement(status, status.GetType());
        if ((root.TryGetProperty("status", out JsonElement value) || root.TryGetProperty("Status", out value)) &&
            value.ValueKind == JsonValueKind.String)
            return value.GetString()!.ToLowerInvariant();
        throw new InvalidOperationException("Preprocessing status response does not contain a string status field.");
    }

    internal static Guid GetUploadedBlobId(JsonElement response)
    {
        if ((response.TryGetProperty("uploaded_blob_id", out JsonElement value) ||
             response.TryGetProperty("UploadedBlobId", out value) || response.TryGetProperty("uploadedBlobId", out value)) &&
            value.ValueKind == JsonValueKind.String && value.TryGetGuid(out Guid blobId) && blobId != Guid.Empty)
            return blobId;
        throw new InvalidOperationException("Preprocessing extract response did not contain an uploaded blob ID.");
    }

    internal static IReadOnlyList<string> GetArtifactPaths(JsonElement result)
    {
        string[] paths = FindArtifactPaths(result).Distinct(StringComparer.Ordinal).ToArray();
        if (paths.Length == 0)
            throw new InvalidOperationException("Preprocessing result does not declare any artifact paths.");
        return paths;
    }

    private static IEnumerable<string> FindArtifactPaths(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                if ((property.NameEquals("artifact_files") || property.NameEquals("ArtifactFiles") ||
                    property.NameEquals("artifactFiles")) && property.Value.ValueKind == JsonValueKind.Array)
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

    private static bool TryReadNumber(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);

    private static bool Same(string first, string second) =>
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
