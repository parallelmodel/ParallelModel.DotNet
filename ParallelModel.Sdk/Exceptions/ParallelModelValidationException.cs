using System.Net;

namespace ParallelModel.Sdk.Exceptions
{
    public sealed class ParallelModelValidationException : ParallelModelApiException
    {
        internal ParallelModelValidationException(
            string message,
            HttpStatusCode status,
            string? code,
            string? detail,
            string? trace,
            string? request,
            IReadOnlyDictionary<string, string[]> errors,
            string? retryAfter)
            : base(message, status, code, detail, trace, request, errors, retryAfter) { }
    }
}