using System.Net;

namespace ParallelModel.Sdk.Exceptions
{
    public class ParallelModelApiException : ParallelModelException
    {
        public HttpStatusCode StatusCode
        {
            get;
        }
        public string? ErrorCode
        {
            get;
        }
        public string? Detail
        {
            get;
        }
        public string? TraceId
        {
            get;
        }
        public string? RequestId
        {
            get;
        }
        public IReadOnlyDictionary<string, string[]> ValidationErrors
        {
            get;
        }
        public string? RetryAfter
        {
            get;
        }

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