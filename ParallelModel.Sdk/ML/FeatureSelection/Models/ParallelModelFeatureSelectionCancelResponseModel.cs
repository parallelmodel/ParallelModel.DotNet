using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureSelection.Models
{
    /// <summary>Represents the response to a ParallelModel feature selection cancellation operation.</summary>
    public abstract class ParallelModelFeatureSelectionCancelResponseModel
    {
        /// <summary>Parses the JSON payload into the declared response model.</summary>
        /// <param name="json">The JSON payload to parse.</param>
        /// <returns>The parsed payload represented by the declared return type.</returns>
        public static ParallelModelFeatureSelectionCancelResponseModel FromJson(string json)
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
            throw new JsonException("JSON does not match a feature selection cancel success or error response.");
        }

        /// <summary>Deserializes the JSON element into the requested type.</summary>
        /// <typeparam name="T">The type to deserialize from JSON.</typeparam>
        /// <param name="element">The JSON element to deserialize.</param>
        /// <returns>The deserialized value.</returns>
        private static T Deserialize<T>(JsonElement element)
            where T : ParallelModelFeatureSelectionCancelResponseModel
        {
            return JsonSerializer.Deserialize<T>(element.GetRawText())
                ?? throw new JsonException($"Could not deserialize {typeof(T).Name} response.");
        }

        /// <summary>Represents the successful form of the operation payload.</summary>
        public sealed class Success : ParallelModelFeatureSelectionCancelResponseModel
        {
            /// <summary>Gets or sets the reported start timestamp of the operation.</summary>
            [JsonPropertyName("start_time")]
            public DateTimeOffset StartTime
            {
                get; set;
            }

            /// <summary>Gets or sets the reported end timestamp of the operation.</summary>
            [JsonPropertyName("end_time")]
            public DateTimeOffset EndTime
            {
                get; set;
            }

            /// <summary>Gets or sets the elapsed time reported by the service, in milliseconds.</summary>
            [JsonPropertyName("elapsed_milliseconds")]
            public double ElapsedMilliseconds
            {
                get; set;
            }

            /// <summary>Gets or sets the identifier of the job.</summary>
            [JsonPropertyName("job_id")]
            public Guid JobId
            {
                get; set;
            }

            /// <summary>Gets or sets the job or operation status reported by the service.</summary>
            [JsonPropertyName("status")]
            public string Status { get; set; } = string.Empty;

            /// <summary>Gets or sets the messaging topic associated with the job.</summary>
            [JsonPropertyName("topic")]
            public string Topic { get; set; } = string.Empty;

            /// <summary>Gets or sets the messaging subscription associated with the job.</summary>
            [JsonPropertyName("subscription")]
            public string Subscription { get; set; } = string.Empty;
        }

        /// <summary>Represents the error form of the operation payload.</summary>
        public sealed class Error : ParallelModelFeatureSelectionCancelResponseModel
        {
            /// <summary>Gets or sets the status code reported by the service.</summary>
            [JsonPropertyName("status_code")]
            public int StatusCode
            {
                get; set;
            }

            /// <summary>Gets or sets whether the service reports the operation as successful.</summary>
            [JsonPropertyName("ok")]
            public bool Ok
            {
                get; set;
            }

            /// <summary>Gets or sets the service-specific error code, when available.</summary>
            [JsonPropertyName("error_code")]
            public string? ErrorCode
            {
                get; set;
            }

            /// <summary>Gets or sets the error detail returned by the service.</summary>
            [JsonPropertyName("detail")]
            public string Detail { get; set; } = string.Empty;

            /// <summary>Gets or sets the trace identifier associated with the service error.</summary>
            [JsonPropertyName("trace_id")]
            public string? TraceId
            {
                get; set;
            }
        }
    }
}