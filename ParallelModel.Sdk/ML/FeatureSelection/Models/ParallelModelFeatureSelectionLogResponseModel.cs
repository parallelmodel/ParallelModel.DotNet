using ParallelModel.Sdk.Exceptions;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureSelection.Models
{
    public sealed class ParallelModelFeatureSelectionLogResponseModel
    {
        [JsonPropertyName("timestamp")]
        public DateTimeOffset Timestamp
        {
            get; init;
        }

        [JsonPropertyName("log")]
        public JsonElement Log
        {
            get; init;
        }

        public static IReadOnlyList<ParallelModelFeatureSelectionLogResponseModel> FromJson(string json)
        {
            try
            {
                JsonDocument jsonDocument = JsonDocument.Parse(json);
                JsonElement entriesJsonElement = jsonDocument.RootElement;
                while (entriesJsonElement.ValueKind == JsonValueKind.Object)
                {
                    if (entriesJsonElement.TryGetProperty("response", out JsonElement response))
                    {
                        entriesJsonElement = response;
                        continue;
                    }
                    if (entriesJsonElement.TryGetProperty("data", out JsonElement data))
                    {
                        entriesJsonElement = data;
                        continue;
                    }
                    break;
                }
                if (entriesJsonElement.ValueKind != JsonValueKind.Array)
                    throw new JsonException("Job log response must contain a JSON array.");
                List<ParallelModelFeatureSelectionLogResponseModel> parallelModelFeatureSelectionLogResponseModelList =
                    new List<ParallelModelFeatureSelectionLogResponseModel>(entriesJsonElement.GetArrayLength());
                int index = 0;
                foreach (JsonElement entry in entriesJsonElement.EnumerateArray())
                {
                    if (entry.ValueKind != JsonValueKind.Object ||
                        !entry.TryGetProperty("timestamp", out JsonElement timestampElement) ||
                        timestampElement.ValueKind != JsonValueKind.String ||
                        !DateTimeOffset.TryParse(
                            timestampElement.GetString(), CultureInfo.InvariantCulture,
                            DateTimeStyles.None, out DateTimeOffset timestamp))
                    {
                        throw new JsonException($"Log entry [{index}] has an invalid or missing timestamp.");
                    }
                    if (!entry.TryGetProperty("log", out JsonElement logElement))
                        throw new JsonException($"Log entry [{index}] is missing log.");
                    JsonElement logObject;
                    if (logElement.ValueKind == JsonValueKind.Object)
                    {
                        logObject = logElement.Clone();
                    }
                    else if (logElement.ValueKind == JsonValueKind.String)
                    {
                        JsonDocument logJsonDocument = JsonDocument.Parse(logElement.GetString()!);
                        if (logJsonDocument.RootElement.ValueKind != JsonValueKind.Object)
                            throw new JsonException($"Log entry [{index}] log must be a JSON object.");
                        logObject = logJsonDocument.RootElement.Clone();
                    }
                    else
                    {
                        throw new JsonException($"Log entry [{index}] log must be a JSON object or an encoded JSON object string.");
                    }
                    parallelModelFeatureSelectionLogResponseModelList.Add(new ParallelModelFeatureSelectionLogResponseModel
                    {
                        Timestamp = timestamp,
                        Log = logObject
                    });
                    index++;
                }
                return parallelModelFeatureSelectionLogResponseModelList;
            }
            catch (JsonException ex)
            {
                throw new ParallelModelResponseDecodeException("Unable to decode job log response.", ex);
            }
        }
    }
}