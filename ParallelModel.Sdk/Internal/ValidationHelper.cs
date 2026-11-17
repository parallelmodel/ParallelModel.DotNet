using ParallelModel.Sdk.Exceptions;

namespace ParallelModel.Sdk.Internal;

internal static class ValidationHelper
{
    internal static string Required(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ParallelModelConfigurationException($"{name} must be a non-empty string.");

        return value.Trim();
    }
}