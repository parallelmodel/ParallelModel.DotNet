using ParallelModel.Sdk.Exceptions;

namespace ParallelModel.Sdk.Internal;

/// <summary>
/// Validates AES-256 encryption keys and constructs the corresponding HTTP headers.
/// </summary>
internal static class EncryptionHelper
{
    /// <summary>
    /// Specifies the default HTTP header name for the first input encryption key.
    /// </summary>
    internal const string Input1Header = "X-ParallelModel-Encryption-Key-Input1";

    /// <summary>
    /// Creates an HTTP header dictionary containing a validated Base64-encoded AES-256 encryption key.
    /// </summary>
    /// <param name="encryptionKey">The Base64-encoded key that must decode to exactly 32 bytes.</param>
    /// <param name="headerName">The header name under which to store the key.</param>
    /// <returns>A dictionary containing the specified header name and trimmed encryption key.</returns>
    /// <exception cref="ParallelModelConfigurationException">The key is missing, contains internal whitespace, is not valid Base64, or does not decode to exactly 32 bytes.</exception>
    internal static Dictionary<string, string> CreateHeaders(
        string encryptionKey,
        string headerName = Input1Header)
    {
        if (string.IsNullOrWhiteSpace(encryptionKey))
            throw new ParallelModelConfigurationException("An AES-256 encryption key is required.");

        string encoded = encryptionKey.Trim();

        if (encoded.Any(char.IsWhiteSpace))
            throw new ParallelModelConfigurationException(
                "Encryption key must be valid Base64 without internal whitespace.");

        byte[] decoded;
        try
        {
            decoded = Convert.FromBase64String(encoded);
        }
        catch (FormatException)
        {
            throw new ParallelModelConfigurationException("Encryption key must be valid Base64.");
        }

        try
        {
            if (decoded.Length != 32)
                throw new ParallelModelConfigurationException(
                    "Encryption key must decode to exactly 32 bytes (AES-256).");
        }
        finally
        {
            Array.Clear(decoded, 0, decoded.Length);
        }

        return new Dictionary<string, string>
        {
            [headerName] = encoded
        };
    }
}