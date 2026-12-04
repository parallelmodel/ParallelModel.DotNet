using System.Collections.Concurrent;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers
{
    public static class SharedCacheHelper
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        private static readonly ConcurrentDictionary<string, SemaphoreSlim> FileLocks = new(
            OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

        // Synchronous access for future xUnit attributes / theory-data discovery.
        public static T? Read<T>(string cacheDirectory, string cacheFileName)
        {
            string cachePath = Path.GetFullPath(Path.Combine(cacheDirectory, cacheFileName));
            try
            {
                using FileStream stream = new(cachePath, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);
                return JsonSerializer.Deserialize<T>(stream, JsonOptions);
            }
            catch (FileNotFoundException)
            {
                return default;
            }
            catch (DirectoryNotFoundException)
            {
                return default;
            }
        }

        public static Task<T?> ReadAsync<T>(string cacheDirectory, string cacheFileName,
            CancellationToken cancellationToken = default) =>
            ReadFileAsync<T>(Path.GetFullPath(Path.Combine(cacheDirectory, cacheFileName)), cancellationToken);

        public static Task SaveAsync<T>(string cacheDirectory, string cacheFileName, T value,
            CancellationToken cancellationToken = default) =>
            UpdateAsync<T>(cacheDirectory, cacheFileName, _ => value, cancellationToken);

        // Atomic read-modify-write; the caller defines the schema and update/merge rules.
        public static async Task UpdateAsync<T>(string cacheDirectory, string cacheFileName,
            Func<T?, T> update, CancellationToken cancellationToken = default)
        {
            string cachePath = Path.GetFullPath(Path.Combine(cacheDirectory, cacheFileName));
            SemaphoreSlim fileLock = FileLocks.GetOrAdd(cachePath, _ => new SemaphoreSlim(1, 1));
            await fileLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                T? current = await ReadFileAsync<T>(cachePath, cancellationToken).ConfigureAwait(false);
                T next = update(current);
                Directory.CreateDirectory(Path.GetDirectoryName(cachePath)!);
                string temporaryPath = $"{cachePath}.{Guid.NewGuid():N}.tmp";
                try
                {
                    await using (FileStream stream = new(temporaryPath, FileMode.CreateNew, FileAccess.Write,
                        FileShare.None, 4096, useAsync: true))
                    {
                        await JsonSerializer.SerializeAsync(stream, next, JsonOptions, cancellationToken)
                            .ConfigureAwait(false);
                        await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                    }
                    File.Move(temporaryPath, cachePath, overwrite: true);
                }
                finally
                {
                    File.Delete(temporaryPath);
                }
            }
            finally
            {
                fileLock.Release();
            }
        }

        private static async Task<T?> ReadFileAsync<T>(string cachePath, CancellationToken cancellationToken)
        {
            try
            {
                await using FileStream stream = new(cachePath, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete, 4096, useAsync: true);
                return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (FileNotFoundException)
            {
                return default;
            }
            catch (DirectoryNotFoundException)
            {
                return default;
            }
        }
    }
}