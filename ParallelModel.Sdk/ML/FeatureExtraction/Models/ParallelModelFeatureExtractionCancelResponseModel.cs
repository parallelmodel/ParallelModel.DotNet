using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureExtraction.Models
{
    public abstract class ParallelModelFeatureExtractionCancelResponseModel
    {
        public static ParallelModelFeatureExtractionCancelResponseModel FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("JSON must not be null or empty.", nameof(json));
            JsonDocument jsonDocument = JsonDocument.Parse(json);
            JsonElement payloadJsonElement = jsonDocument.RootElement;
            if (payloadJsonElement.ValueKind != JsonValueKind.Object)
                throw new JsonException("The cancel response must be a JSON object.");
            if (payloadJsonElement.TryGetProperty("response", out JsonElement response))
            {
                if (response.ValueKind != JsonValueKind.Object)
                    throw new JsonException("'response' must be a JSON object.");
                payloadJsonElement = response;
            }
            if (payloadJsonElement.TryGetProperty("data", out JsonElement data))
            {
                if (data.ValueKind != JsonValueKind.Object)
                    throw new JsonException("'data' must be a JSON object.");
                return Deserialize<Success>(data);
            }
            bool hasErrorFields =
                payloadJsonElement.TryGetProperty("detail", out _) ||
                payloadJsonElement.TryGetProperty("error_code", out _) ||
                payloadJsonElement.TryGetProperty("trace_id", out _);
            bool explicitlyFailed =
                payloadJsonElement.TryGetProperty("ok", out JsonElement ok) &&
                ok.ValueKind == JsonValueKind.False;
            if (hasErrorFields || explicitlyFailed)
                return Deserialize<Error>(payloadJsonElement);
            if (payloadJsonElement.TryGetProperty("job_id", out _) &&
                payloadJsonElement.TryGetProperty("status", out _))
                return Deserialize<Success>(payloadJsonElement);
            throw new JsonException("JSON does not match a feature extraction cancel success or error response.");
        }

        private static T Deserialize<T>(JsonElement element)
            where T : ParallelModelFeatureExtractionCancelResponseModel
        {
            return JsonSerializer.Deserialize<T>(element.GetRawText())
                ?? throw new JsonException($"Could not deserialize {typeof(T).Name} response.");
        }

        public sealed class Success : ParallelModelFeatureExtractionCancelResponseModel
        {
            [JsonPropertyName("start_time")]
            public DateTimeOffset StartTime
            {
                get; set;
            }

            [JsonPropertyName("end_time")]
            public DateTimeOffset EndTime
            {
                get; set;
            }

            [JsonPropertyName("elapsed_milliseconds")]
            public double ElapsedMilliseconds
            {
                get; set;
            }

            [JsonPropertyName("job_id")]
            public Guid JobId
            {
                get; set;
            }

            [JsonPropertyName("status")]
            public string Status { get; set; } = string.Empty;

            [JsonPropertyName("topic")]
            public string Topic { get; set; } = string.Empty;

            [JsonPropertyName("subscription")]
            public string Subscription { get; set; } = string.Empty;
        }

        public sealed class Error : ParallelModelFeatureExtractionCancelResponseModel
        {
            [JsonPropertyName("status_code")]
            public int StatusCode
            {
                get; set;
            }

            [JsonPropertyName("ok")]
            public bool Ok
            {
                get; set;
            }

            [JsonPropertyName("error_code")]
            public string? ErrorCode
            {
                get; set;
            }

            [JsonPropertyName("detail")]
            public string Detail { get; set; } = string.Empty;

            [JsonPropertyName("trace_id")]
            public string? TraceId
            {
                get; set;
            }
        }
    }
}