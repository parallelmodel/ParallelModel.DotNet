using System.Net;

namespace ParallelModel.Sdk.Exceptions
{
    /// <summary>
    /// Represents an API error and exposes the HTTP status and available diagnostic details.
    /// </summary>
    public class ParallelModelApiException : ParallelModelException
    {
        /// <summary>
        /// Gets the HTTP status code associated with the error.
        /// </summary>
        public HttpStatusCode StatusCode
        {
            get;
        }
        /// <summary>
        /// Gets the API error code, if available.
        /// </summary>
        public string? ErrorCode
        {
            get;
        }
        /// <summary>
        /// Gets the additional error detail, if available.
        /// </summary>
        public string? Detail
        {
            get;
        }
        /// <summary>
        /// Gets the trace identifier, if available.
        /// </summary>
        public string? TraceId
        {
            get;
        }
        /// <summary>
        /// Gets the request or correlation identifier, if available.
        /// </summary>
        public string? RequestId
        {
            get;
        }
        /// <summary>
        /// Gets the validation error messages grouped by field name.
        /// </summary>
        public IReadOnlyDictionary<string, string[]> ValidationErrors
        {
            get;
        }
        /// <summary>
        /// Gets the Retry-After header value, if available.
        /// </summary>
        public string? RetryAfter
        {
            get;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ParallelModelApiException"/> class.
        /// </summary>
        /// <param name="message">The message describing the error.</param>
        /// <param name="statusCode">The HTTP status code associated with the error.</param>
        /// <param name="errorCode">The optional API error code.</param>
        /// <param name="detail">The optional additional error detail.</param>
        /// <param name="traceId">The optional trace identifier.</param>
        /// <param name="requestId">The optional request or correlation identifier.</param>
        /// <param name="validationErrors">The validation error messages grouped by field name.</param>
        /// <param name="retryAfter">The optional Retry-After header value.</param>
        internal ParallelModelApiException(
            string message,
            HttpStatusCode statusCode,
            string? errorCode,
            string? detail,
            string? traceId,
            string? requestId,
            IReadOnlyDictionary<string, string[]> validationErrors,
            string? retryAfter)
            : base(message)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode;
            Detail = detail;
            TraceId = traceId;
            RequestId = requestId;
            ValidationErrors = validationErrors;
            RetryAfter = retryAfter;
        }
    }
}