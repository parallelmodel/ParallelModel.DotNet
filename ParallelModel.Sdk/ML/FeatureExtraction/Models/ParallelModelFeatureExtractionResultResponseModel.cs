using ParallelModel.Sdk.Exceptions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureExtraction.Models;

public sealed class ParallelModelFeatureExtractionResultResponseModel
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Properties { get; set; } = new();

    [JsonIgnore]
    public IReadOnlyList<string>? ArtifactFiles
    {
        get
        {
            if (!Properties.TryGetValue("artifact_files", out JsonElement items))
                return null;
            if (items.ValueKind != JsonValueKind.Array)
                throw new JsonException("artifact_files must be a JSON array.");
            List<string> paths = new();
            foreach (JsonElement item in items.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.String)
                    throw new JsonException("artifact_files entries must be JSON strings.");
                paths.Add(item.GetString()!);
            }
            return paths;
        }
    }

    public static ParallelModelFeatureExtractionResultResponseModel FromJson(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return FromJson(document.RootElement);
        }
        catch (JsonException ex)
        {
            throw new ParallelModelResponseDecodeException(
                "Unable to decode feature extraction result response.", ex);
        }
    }

    public static ParallelModelFeatureExtractionResultResponseModel FromJson(JsonElement json)
    {
        try
        {
            if (json.ValueKind != JsonValueKind.Object)
                throw new JsonException("FeatureExtraction result response must be a JSON object.");
            return json.Deserialize<ParallelModelFeatureExtractionResultResponseModel>()
                ?? throw new JsonException("FeatureExtraction result response was null.");
        }
        catch (JsonException ex)
        {
            throw new ParallelModelResponseDecodeException(
                "Unable to decode feature extraction result response.", ex);
        }
    }
}