using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

public sealed class TorchGeometricDatasetAlgorithmParams
{
    [JsonPropertyName("augmented")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Augmented
    {
        get; set;
    }

    [JsonPropertyName("average_degree")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? AverageDegree
    {
        get; set;
    }

    [JsonPropertyName("avg_degree")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? AvgDegree
    {
        get; set;
    }

    [JsonPropertyName("avg_num_channels")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? AvgNumChannels
    {
        get; set;
    }

    [JsonPropertyName("avg_num_nodes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? AvgNumNodes
    {
        get; set;
    }

    [JsonPropertyName("block_sizes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<int>? BlockSizes
    {
        get; set;
    }

    [JsonPropertyName("case_name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CaseName
    {
        get; set;
    }

    [JsonPropertyName("categories")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Categories
    {
        get; set;
    }

    [JsonPropertyName("category")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Category
    {
        get; set;
    }

    [JsonPropertyName("dataset")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Dataset
    {
        get; set;
    }

    [JsonPropertyName("depth")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Depth
    {
        get; set;
    }

    [JsonPropertyName("edge_prob")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? EdgeProb
    {
        get; set;
    }

    [JsonPropertyName("edge_probs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<List<double>>? EdgeProbs
    {
        get; set;
    }

    [JsonPropertyName("feature")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Feature
    {
        get; set;
    }

    [JsonPropertyName("graph_generator")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GraphGenerator
    {
        get; set;
    }

    [JsonPropertyName("graph_generator_kwargs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DatasetGraphGeneratorKwargs? GraphGeneratorKwargs
    {
        get; set;
    }

    [JsonPropertyName("group")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Group
    {
        get; set;
    }

    [JsonPropertyName("height")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Height
    {
        get; set;
    }

    [JsonPropertyName("hetero")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Hetero
    {
        get; set;
    }

    [JsonPropertyName("homophily")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Homophily
    {
        get; set;
    }

    [JsonPropertyName("max_path_length")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxPathLength
    {
        get; set;
    }

    [JsonPropertyName("motif_generator")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MotifGenerator
    {
        get; set;
    }

    [JsonPropertyName("name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name
    {
        get; set;
    }

    [JsonPropertyName("node_homophily_ratio")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? NodeHomophilyRatio
    {
        get; set;
    }

    [JsonPropertyName("num_channels")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumChannels
    {
        get; set;
    }

    [JsonPropertyName("num_classes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumClasses
    {
        get; set;
    }

    [JsonPropertyName("num_edge_types")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumEdgeTypes
    {
        get; set;
    }

    [JsonPropertyName("num_edges")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumEdges
    {
        get; set;
    }

    [JsonPropertyName("num_graphs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumGraphs
    {
        get; set;
    }

    [JsonPropertyName("num_groups")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumGroups
    {
        get; set;
    }

    [JsonPropertyName("num_infected_nodes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumInfectedNodes
    {
        get; set;
    }

    [JsonPropertyName("num_motifs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumMotifs
    {
        get; set;
    }

    [JsonPropertyName("num_node_types")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumNodeTypes
    {
        get; set;
    }

    [JsonPropertyName("num_nodes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumNodes
    {
        get; set;
    }

    [JsonPropertyName("num_nodes_per_class")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumNodesPerClass
    {
        get; set;
    }

    [JsonPropertyName("pair")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Pair
    {
        get; set;
    }

    [JsonPropertyName("partiality")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Partiality
    {
        get; set;
    }

    [JsonPropertyName("preprocess")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Preprocess
    {
        get; set;
    }

    [JsonPropertyName("root")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Root
    {
        get; set;
    }

    [JsonPropertyName("setting")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Setting
    {
        get; set;
    }

    [JsonPropertyName("size")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Size
    {
        get; set;
    }

    [JsonPropertyName("split")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Split
    {
        get; set;
    }

    [JsonPropertyName("subset")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Subset
    {
        get; set;
    }

    [JsonPropertyName("task")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Task
    {
        get; set;
    }

    [JsonPropertyName("test_area")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? TestArea
    {
        get; set;
    }

    [JsonPropertyName("tokenizer_name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TokenizerName
    {
        get; set;
    }

    [JsonPropertyName("train")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Train
    {
        get; set;
    }

    [JsonPropertyName("use_node_attr")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? UseNodeAttr
    {
        get; set;
    }

    [JsonPropertyName("use_pcst")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? UsePcst
    {
        get; set;
    }

    [JsonPropertyName("width")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Width
    {
        get; set;
    }
}