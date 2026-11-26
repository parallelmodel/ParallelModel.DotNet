using Microsoft.VisualBasic.FileIO;
using ParallelModel.Sdk.Blob;
using System.Text;
using static ParallelModel.Sdk.UnitTests.Helpers.TestJobHelper;

namespace ParallelModel.Sdk.UnitTests.Helpers;

internal static class TestInputMetadataHelper
{
    internal sealed record InputMetadata(string[] FeatureColumns, string? TargetColumn);

    // Read request metadata only. Never inspect data rows, align partitions,
    // reconstruct targets, modify CSV files, or upload replacement blobs.
    internal static async Task<InputMetadata> ReadCsvMetadataAsync(
        ParallelModelClient parallelModelClient,
        Guid modelId,
        Guid trainBlobId,
        Guid testBlobId,
        string encryptionKey,
        CancellationToken cancellationToken)
    {
        ParallelModelBlobClient parallelModelBlobClient = new(parallelModelClient);
        string[] headers = await ReadHeadersAsync(parallelModelBlobClient, modelId,
            trainBlobId, encryptionKey, cancellationToken);
        string[] testHeaders = await ReadHeadersAsync(parallelModelBlobClient, modelId,
            testBlobId, encryptionKey, cancellationToken);
        string? targetColumn = headers.FirstOrDefault(column =>
            string.Equals(column, "target", StringComparison.OrdinalIgnoreCase))
            ?? headers.FirstOrDefault(column =>
                string.Equals(column, "label", StringComparison.OrdinalIgnoreCase));
        HashSet<string> excludedColumns = new(StringComparer.OrdinalIgnoreCase)
        {
            "target", "label", "partition", "row_index", "index", "Unnamed: 0"
        };
        HashSet<string> testColumns = new(testHeaders, StringComparer.Ordinal);
        if (targetColumn is not null && !testColumns.Contains(targetColumn))
            throw new FormatException($"Target column '{targetColumn}' is missing from the test CSV.");

        string[] featureColumns = headers
            .Where(column => !excludedColumns.Contains(column) && testColumns.Contains(column))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        if (featureColumns.Length == 0)
            throw new FormatException("Train and test CSVs have no common feature columns.");
        return new InputMetadata(featureColumns, targetColumn);
    }
    private static async Task<string[]> ReadHeadersAsync(
        ParallelModelBlobClient parallelModelBlobClient,
        Guid modelId,
        Guid blobId,
        string encryptionKey,
        CancellationToken cancellationToken)
    {
        byte[] bytes = await RetryAsync(() => parallelModelBlobClient.DownloadBytesAsync(
            modelId, blobId, encryptionKey), cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        using MemoryStream memoryStream = new(bytes, writable: false);
        using StreamReader streamReader = new(memoryStream, Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true);
        using TextFieldParser textFieldParser = new(streamReader)
        {
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        textFieldParser.SetDelimiters(",");
        return textFieldParser.ReadFields() ?? [];
    }
}
