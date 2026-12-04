using System.Net;
using System.Text.Json;

namespace ParallelModel.Sdk
{
    /// <summary>
    /// Represents an untyped ParallelModel API response, preserving the HTTP status, parsed JSON data, original response text and headers.
    /// </summary>
    /// <param name="StatusCode">The HTTP status code returned by the API.</param>
    /// <param name="Data">The parsed JSON response body, or null when no parsed JSON is available.</param>
    /// <param name="Text">The original response body as text.</param>
    /// <param name="Headers">The response headers and their string values.</param>
    public sealed record ParallelModelResponse(
        HttpStatusCode StatusCode,
        JsonElement? Data,
        string Text,
        IReadOnlyDictionary<string, string> Headers)
    {
        /// <summary>
        /// Gets a value indicating whether the HTTP status code is in the successful 2xx range.
        /// </summary>
        public bool Ok => (int)StatusCode is >= 200 and < 300;
        /// <summary>
        /// Gets the numeric representation of the HTTP status code.
        /// </summary>
        public int StatusCodeNumber => (int)StatusCode;
    }
}