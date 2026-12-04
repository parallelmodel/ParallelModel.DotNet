using System.Net;

namespace ParallelModel.Sdk;

/// <summary>
/// Represents a ParallelModel API response with a strongly typed data payload while retaining the HTTP status, original response text and headers.
/// </summary>
/// <typeparam name="TData">The reference type used to represent the response data.</typeparam>
/// <param name="StatusCode">The HTTP status code returned by the API.</param>
/// <param name="Data">The deserialized response data, or null when no typed data is available.</param>
/// <param name="Text">The original response body as text.</param>
/// <param name="Headers">The response headers and their string values.</param>
public sealed record ParallelModelResponse<TData>(
    HttpStatusCode StatusCode,
    TData? Data,
    string Text,
    IReadOnlyDictionary<string, string> Headers)
    where TData : class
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