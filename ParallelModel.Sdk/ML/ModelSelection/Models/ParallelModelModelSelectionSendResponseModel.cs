using ParallelModel.Sdk.Exceptions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.ModelSelection.Models;

/// <summary>Represents the response to a ParallelModel model selection job submission.</summary>
public sealed class ParallelModelModelSelectionSendResponseModel
{
    /// <summary>Gets or sets the reported start timestamp of the operation.</summary>
    [JsonPropertyName("start_time")]
    public DateTimeOffset StartTime
    {
        get; init;
    }

    /// <summary>Gets or sets the reported end timestamp of the operation.</summary>
    [JsonPropertyName("end_time")]
    public DateTimeOffset EndTime
    {
        get; init;
    }

    /// <summary>Gets or sets the elapsed time reported by the service, in milliseconds.</summary>
    [JsonPropertyName("elapsed_milliseconds")]
    public double ElapsedMilliseconds
    {
        get; init;
    }

    /// <summary>Gets or sets the job or operation status reported by the service.</summary>
    [JsonPropertyName("status")]
    public string? Status
    {
        get; init;
    }

    /// <summary>Gets or sets the identifier of the job.</summary>
    [JsonPropertyName("job_id")]
    public Guid JobId
    {
        get; init;
    }

    /// <summary>Gets or sets the messaging topic associated with the job.</summary>
    [JsonPropertyName("topic")]
    public string? Topic
    {
        get; init;
    }

    /// <summary>Gets or sets the messaging subscription associated with the job.</summary>
    [JsonPropertyName("subscription")]
    public string? Subscription
    {
        get; init;
    }

    /// <summary>Gets or sets the published request information returned after job submission.</summary>
    [JsonPropertyName("send_request_model")]
    public JsonElement? SendRequestModel
    {
        get; init;
    }

    /// <summary>Parses the JSON payload into the declared response model.</summary>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The parsed payload represented by the declared return type.</returns>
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
