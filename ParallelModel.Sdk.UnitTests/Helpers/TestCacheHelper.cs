using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers
{
    internal static class TestCacheHelper
    {
        internal sealed record FeatureSelectionCacheEntry(string Dataset, string Modelselection,
            string Impute, string Preprocessing, string Algorithm, string Partition,
            Guid BlobId, string ArtifactPath, Guid InputBlobId);
        internal static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = true
        };
        internal static bool Same(string? left, string? right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

        internal static FeatureSelectionCacheEntry RequirePartition(IEnumerable<FeatureSelectionCacheEntry> matchingEntries, string partition)
        {
            FeatureSelectionCacheEntry[] partitionEntries = matchingEntries.Where(entry => Same(entry.Partition, partition)).ToArray();
            if (partitionEntries.Length != 1 || partitionEntries[0].BlobId == Guid.Empty || partitionEntries[0].InputBlobId == Guid.Empty)
                throw new FormatException($"Expected exactly one valid selected_dataset.csv cache entry for '{partition}', found {partitionEntries.Length}.");
            return partitionEntries[0];
        }

        internal static Task<Guid?> FindImputedBlobIdAsync(string cacheDirectory, FeatureSelectionCacheEntry featureSelectionCacheEntry,
            CancellationToken cancellationToken) => FindParentBlobIdAsync(cacheDirectory, "ml.preprocessing.json",
                featureSelectionCacheEntry, featureSelectionCacheEntry.InputBlobId, cancellationToken);

        internal static async Task<Guid?> FindParentBlobIdAsync(string cacheDirectory, string cacheFileName,
            FeatureSelectionCacheEntry featureSelectionCacheEntry, Guid childBlobId, CancellationToken cancellationToken)
        {
            string cachePath = Path.Combine(cacheDirectory, cacheFileName);
            if (!File.Exists(cachePath))
                return null;
            using JsonDocument jsonDocument = JsonDocument.Parse(await File.ReadAllTextAsync(cachePath, cancellationToken));
            HashSet<Guid> parentBlobIds = new();
            foreach (JsonElement cacheEntry in jsonDocument.RootElement.EnumerateArray())
            {
                if (!cacheEntry.TryGetProperty("blobId", out JsonElement blobIdElement) ||
                    !Guid.TryParse(blobIdElement.ToString(), out Guid blobId) || blobId != childBlobId)
                    continue;
                if (cacheEntry.TryGetProperty("dataset", out JsonElement datasetElement) &&
                    !Same(datasetElement.GetString(), featureSelectionCacheEntry.Dataset))
                    throw new FormatException($"Dataset mismatch for {childBlobId} in {cacheFileName}.");
                if (cacheEntry.TryGetProperty("partition", out JsonElement partitionElement) &&
                    !Same(partitionElement.GetString(), featureSelectionCacheEntry.Partition))
                    throw new FormatException($"Partition mismatch for {childBlobId} in {cacheFileName}.");
                if (cacheEntry.TryGetProperty("inputBlobId", out JsonElement inputBlobIdElement) &&
                    Guid.TryParse(inputBlobIdElement.ToString(), out Guid inputBlobId) && inputBlobId != Guid.Empty)
                    parentBlobIds.Add(inputBlobId);
            }
            if (parentBlobIds.Count > 1)
                throw new FormatException($"Ambiguous parent blob IDs for {childBlobId} in {cacheFileName}.");
            return parentBlobIds.Count == 1 ? parentBlobIds.Single() : null;
        }

        internal static async Task<(FeatureSelectionCacheEntry Train, FeatureSelectionCacheEntry Test)> LoadFeatureSelectionAsync(
            string cacheDirectory, string dataset, string modelselection, string impute, string preprocessing, string featureselection,
            CancellationToken cancellationToken)
        {
            string featureSelectionCachePath = Path.Combine(cacheDirectory, "ml.featureselection.json");
            if (!File.Exists(featureSelectionCachePath))
                featureSelectionCachePath = Path.Combine(cacheDirectory, "mlml.featureselection.json");
            if (!File.Exists(featureSelectionCachePath))
                throw new FileNotFoundException("Feature selection cache not found.", featureSelectionCachePath);
            List<FeatureSelectionCacheEntry> featureSelectionCacheEntries = JsonSerializer.Deserialize<List<FeatureSelectionCacheEntry>>(
                await File.ReadAllTextAsync(featureSelectionCachePath, cancellationToken), JsonOptions)
                ?? throw new JsonException("Feature selection cache is empty.");
            FeatureSelectionCacheEntry[] matchingEntries = featureSelectionCacheEntries.Where(entry =>
                Same(entry.Dataset, dataset) && Same(entry.Modelselection, modelselection) && Same(entry.Impute, impute) &&
                Same(entry.Preprocessing, preprocessing) && Same(entry.Algorithm, featureselection) &&
                Same(Path.GetFileName(entry.ArtifactPath.Replace('\\', '/')), "selected_dataset.csv")).ToArray();
            FeatureSelectionCacheEntry trainCacheEntry = RequirePartition(matchingEntries, "train");
            FeatureSelectionCacheEntry testCacheEntry = RequirePartition(matchingEntries, "test");
            Assert.NotEqual(trainCacheEntry.BlobId, testCacheEntry.BlobId);
            return (trainCacheEntry, testCacheEntry);
        }
        private static readonly SemaphoreSlim CacheGate = new(1, 1);
        internal static async Task UpsertAsync<T>(string cacheDirectory, string cacheFileName, T[] newEntries,
            Func<T,T,bool> sameEntry, CancellationToken cancellationToken)
        {
            await CacheGate.WaitAsync(cancellationToken);
            try
            {
                string cachePath = Path.Combine(cacheDirectory, cacheFileName);
                List<T> entries = File.Exists(cachePath)
                    ? JsonSerializer.Deserialize<List<T>>(await File.ReadAllTextAsync(cachePath, cancellationToken), JsonOptions)
                        ?? throw new JsonException("Cache is null.") : new List<T>();
                foreach (T entry in newEntries)
                {
                    entries.RemoveAll(existing => sameEntry(existing, entry));
                    entries.Add(entry);
                }
                await TestResponseWriterHelper.WriteFileAsync(cachePath, JsonSerializer.SerializeToUtf8Bytes(entries, JsonOptions), cancellationToken);
            }
            finally { CacheGate.Release(); }
        }

    }
}
