using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

/// <summary>Contains additional arguments for a dataset graph generator.</summary>
public sealed class DatasetGraphGeneratorKwargs
{
    /// <summary>Gets or sets the probability of an edge in graph generation.</summary>
    [JsonPropertyName("edge_prob")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? EdgeProb
    {
        get; set;
    }

    /// <summary>Gets or sets the number of edges.</summary>
    [JsonPropertyName("num_edges")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumEdges
    {
        get; set;
    }

    /// <summary>Gets or sets the number of nodes.</summary>
    [JsonPropertyName("num_nodes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumNodes
    {
        get; set;
    }
}