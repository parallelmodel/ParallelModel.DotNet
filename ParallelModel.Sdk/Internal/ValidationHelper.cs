using ParallelModel.Sdk.Exceptions;

namespace ParallelModel.Sdk.Internal;

/// <summary>
/// Provides validation of required SDK configuration values.
/// </summary>
internal static class ValidationHelper
{
    /// <summary>
    /// Validates that a required string is not null, empty or whitespace.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="name">The configuration name to include in the error message.</param>
    /// <returns>The validated string with leading and trailing whitespace removed.</returns>
    /// <exception cref="ParallelModelConfigurationException">The supplied value is null, empty or whitespace.</exception>
    internal static string Required(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ParallelModelConfigurationException($"{name} must be a non-empty string.");

        return value.Trim();
    }
}