namespace ParallelModel.Sdk.ML.Pipeline.Internal
{
    internal sealed record JobOperations(
        Func<CancellationToken, Task<object>> Send,
        Func<Guid, CancellationToken, Task<object>> Status,
        Func<Guid, CancellationToken, Task<object>> Logs,
        Func<Guid, CancellationToken, Task<object>> Result,
        Func<Guid, string, CancellationToken, Task<object>> Extract);
}