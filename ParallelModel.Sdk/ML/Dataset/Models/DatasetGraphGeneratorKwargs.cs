using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

public sealed class DatasetGraphGeneratorKwargs
{
    [JsonPropertyName("edge_prob")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? EdgeProb
    {
        get; set;
    }

    [JsonPropertyName("num_edges")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumEdges
    {
        get; set;
    }

    [JsonPropertyName("num_nodes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumNodes
    {
        get; set;
    }
}