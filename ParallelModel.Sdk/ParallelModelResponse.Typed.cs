using System.Net;

namespace ParallelModel.Sdk;

public sealed record ParallelModelResponse<TData>(
    HttpStatusCode StatusCode,
    TData? Data,
    string Text,
    IReadOnlyDictionary<string, string> Headers)
    where TData : class
{
    public bool Ok => (int)StatusCode is >= 200 and < 300;
    public int StatusCodeNumber => (int)StatusCode;
}