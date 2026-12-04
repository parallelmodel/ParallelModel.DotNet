namespace ParallelModel.Sdk.Shared.Model.Models;

/// <summary>
/// Specifies the combinable access types for a model.
/// </summary>
[Flags]
public enum ModelAccessType
{
    /// <summary>
    /// No access type is selected.
    /// </summary>
    None = 0,
    /// <summary>
    /// Access through the .NET SDK.
    /// </summary>
    DotNet = 1 << 0,
    /// <summary>
    /// Access through the Java SDK.
    /// </summary>
    Java = 1 << 1,
    /// <summary>
    /// Access through the TypeScript SDK.
    /// </summary>
    TypeScript = 1 << 2,
    /// <summary>
    /// Access through the Python SDK.
    /// </summary>
    Python = 1 << 3,
    /// <summary>
    /// Access through the PHP SDK.
    /// </summary>
    PHP = 1 << 4
}
