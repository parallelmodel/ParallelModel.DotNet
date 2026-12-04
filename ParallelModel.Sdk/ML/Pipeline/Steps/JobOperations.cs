namespace ParallelModel.Sdk.ML.Pipeline.Internal
{
    /// <summary>Groups the delegates used to submit, monitor and extract a pipeline job.</summary>
    /// <param name="Send">The delegate that submits the job.</param>
    /// <param name="Status">The job or operation status reported by the service.</param>
    /// <param name="Logs">The delegate that retrieves logs for a job.</param>
    /// <param name="Result">The delegate that retrieves the result of a job.</param>
    /// <param name="Extract">The delegate that requests extraction of a file from a job artifact.</param>
    internal sealed record JobOperations(
        Func<CancellationToken, Task<object>> Send,
        Func<Guid, CancellationToken, Task<object>> Status,
        Func<Guid, CancellationToken, Task<object>> Logs,
        Func<Guid, CancellationToken, Task<object>> Result,
        Func<Guid, string, CancellationToken, Task<object>> Extract);
}