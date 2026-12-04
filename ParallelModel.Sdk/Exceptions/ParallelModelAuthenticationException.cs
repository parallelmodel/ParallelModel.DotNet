using System.Net;

namespace ParallelModel.Sdk.Exceptions
{
    /// <summary>
    /// Represents an authentication failure returned by the API or OAuth server.
    /// </summary>
    public sealed class ParallelModelAuthenticationException : ParallelModelApiException
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ParallelModelAuthenticationException"/> class.
        /// </summary>
        /// <param name="message">The message describing the error.</param>
        /// <param name="status">The HTTP status code associated with the error.</param>
        /// <param name="code">The optional API error code.</param>
        /// <param name="detail">The optional additional error detail.</param>
        /// <param name="trace">The optional trace identifier.</param>
        /// <param name="request">The optional request or correlation identifier.</param>
        /// <param name="errors">The validation error messages grouped by field name.</param>
        /// <param name="retryAfter">The optional Retry-After header value.</param>
        internal ParallelModelAuthenticationException(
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