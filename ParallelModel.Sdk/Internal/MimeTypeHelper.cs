namespace ParallelModel.Sdk.Internal;

/// <summary>
/// Determines MIME types from file name extensions.
/// </summary>
internal static class MimeTypeHelper
{
    /// <summary>
    /// Determines a MIME type from the file extension using a case-insensitive comparison.
    /// </summary>
    /// <param name="path">The file path or file name to inspect.</param>
    /// <returns>The MIME type associated with the extension, or application/octet-stream for an unrecognized extension.</returns>
    internal static string GuessMimeType(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".svg" => "image/svg+xml",
        ".csv" => "text/csv; charset=utf-8",
        ".tsv" or ".txv" => "text/tab-separated-values; charset=utf-8",
        ".txt" or ".log" => "text/plain; charset=utf-8",
        ".json" => "application/json",
        ".jsonl" => "application/x-ndjson",
        ".pdf" => "application/pdf",
        ".zip" => "application/zip",
        ".joblib" or ".job" or ".pkl" or ".pickle" => "application/octet-stream",
        ".npy" or ".npz" => "application/octet-stream",
        ".parquet" => "application/vnd.apache.parquet",
        ".yaml" or ".yml" => "application/yaml",
        ".md" => "text/markdown; charset=utf-8",
        _ => "application/octet-stream"
    };

}