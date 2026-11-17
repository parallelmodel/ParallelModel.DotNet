using ParallelModel.Sdk.Exceptions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.ModelSelection.Models;

public sealed class ParallelModelModelSelectionSendResponseModel
{
    [JsonPropertyName("start_time")]
    public DateTimeOffset StartTime
    {
        get; init;
    }

    [JsonPropertyName("end_time")]
    public DateTimeOffset EndTime
    {
        get; init;
    }

    [JsonPropertyName("elapsed_milliseconds")]
    public double ElapsedMilliseconds
    {
        get; init;
    }

    [JsonPropertyName("status")]
    public string? Status
    {
        get; init;
    }

    [JsonPropertyName("job_id")]
    public Guid JobId
    {
        get; init;
    }

    [JsonPropertyName("topic")]
    public string? Topic
    {
        get; init;
    }

    [JsonPropertyName("subscription")]
    public string? Subscription
    {
        get; init;
    }

    [JsonPropertyName("send_request_model")]
    public JsonElement? SendRequestModel
    {
        get; init;
    }

    public static ParallelModelModelSelectionSendResponseModel FromJson(string json)
    {
        try
        {
            JsonDocument doc = JsonDocument.Parse(json);
            JsonElement payload = doc.RootElement;
            if (payload.ValueKind != JsonValueKind.Object)
                throw new JsonException("Model-selection send response must be a JSON object.");
            if (payload.TryGetProperty("response", out JsonElement response) &&
                response.ValueKind == JsonValueKind.Object)
                payload = response;
            if (payload.TryGetProperty("data", out JsonElement data) &&
                data.ValueKind == JsonValueKind.Object)
                payload = data;
            if (!payload.TryGetProperty("job_id", out _) ||
                !payload.TryGetProperty("status", out _))
                throw new JsonException("Model-selection send response is missing job_id or status.");
            return payload.Deserialize<ParallelModelModelSelectionSendResponseModel>()
                ?? throw new JsonException("Model-selection send response could not be deserialized.");
        }
        catch (JsonException ex)
        {
            throw new ParallelModelResponseDecodeException(
                "Unable to decode model-selection send response.", ex);
        }
    }
}
