using System.Net;
using System.Text.Json;

namespace ParallelModel.Sdk
{
    public sealed record ParallelModelResponse(
        HttpStatusCode StatusCode,
        JsonElement? Data,
        string Text,
        IReadOnlyDictionary<string, string> Headers)
    {
        public bool Ok => (int)StatusCode is >= 200 and < 300;
        public int StatusCodeNumber => (int)StatusCode;
    }
}