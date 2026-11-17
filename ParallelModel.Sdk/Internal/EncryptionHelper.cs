using ParallelModel.Sdk.Exceptions;

namespace ParallelModel.Sdk.Internal;

internal static class EncryptionHelper
{
    internal const string Input1Header = "X-ParallelModel-Encryption-Key-Input1";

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