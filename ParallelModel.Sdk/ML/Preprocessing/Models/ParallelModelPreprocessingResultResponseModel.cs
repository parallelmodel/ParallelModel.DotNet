using ParallelModel.Sdk.Exceptions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Preprocessing.Models;

/// <summary>Contains the reported result of a ParallelModel preprocessing job.</summary>
public sealed class ParallelModelPreprocessingResultResponseModel
{
    /// <summary>Gets or sets the additional JSON properties reported by the service.</summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement> Properties { get; set; } = new();

    /// <summary>Gets the files reported in the artifact manifest.</summary>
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

    /// <summary>Parses the JSON payload into the declared response model.</summary>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The parsed payload represented by the declared return type.</returns>
    public static ParallelModelPreprocessingResultResponseModel FromJson(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return FromJson(document.RootElement);
        }
        catch (JsonException ex)
        {
            throw new ParallelModelResponseDecodeException(
                "Unable to decode preprocessing result response.", ex);
        }
    }

    /// <summary>Parses the JSON payload into the declared response model.</summary>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The parsed payload represented by the declared return type.</returns>
    public static ParallelModelPreprocessingResultResponseModel FromJson(JsonElement json)
    {
        try
        {
            if (json.ValueKind != JsonValueKind.Object)
                throw new JsonException("Preprocessing result response must be a JSON object.");
            return json.Deserialize<ParallelModelPreprocessingResultResponseModel>()
                ?? throw new JsonException("Preprocessing result response was null.");
        }
        catch (JsonException ex)
        {
            throw new ParallelModelResponseDecodeException(
                "Unable to decode preprocessing result response.", ex);
        }
    }
}