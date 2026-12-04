namespace ParallelModel.Sdk.Shared.Model.Models;

[Flags]
public enum ModelAccessType
{
    None = 0,
    DotNet = 1 << 0,
    Java = 1 << 1,
    TypeScript = 1 << 2,
    Python = 1 << 3,
    PHP = 1 << 4
}
