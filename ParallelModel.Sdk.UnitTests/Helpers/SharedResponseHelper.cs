using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers
{
    public static class SharedResponseHelper
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        // Serialise the actual SDK response, including derived response properties.
        // No response wrapper, conversion model, filtering or validation.
        public static async Task SaveAsync<T>(string directory, string fileName, T response,
            CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(directory);
            string filePath = Path.Combine(directory, fileName);
            await using FileStream stream = File.Create(filePath);
            await JsonSerializer.SerializeAsync(stream, response,
                response is null ? typeof(T) : response.GetType(), JsonOptions, cancellationToken);
        }

        // Use when the caller actually has the original HTTP response bytes.
        public static Task SaveRawAsync(string directory, string fileName, byte[] responseBytes,
            CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(directory);
            return File.WriteAllBytesAsync(Path.Combine(directory, fileName), responseBytes, cancellationToken);
        }

        // Exception diagnostics are not represented as an API response.
        public static Task SaveExceptionAsync(string directory, string fileName, Exception exception,
            CancellationToken cancellationToken = default)
        {
            Directory.CreateDirectory(directory);
            return File.WriteAllTextAsync(Path.Combine(directory, fileName), exception.ToString(),
                Encoding.UTF8, cancellationToken);
        }
    }
}