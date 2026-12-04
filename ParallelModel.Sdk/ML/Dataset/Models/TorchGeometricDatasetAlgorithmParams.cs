using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

/// <summary>Contains optional parameters for PyTorch Geometric dataset loading and generation.</summary>
public sealed class TorchGeometricDatasetAlgorithmParams
{
    /// <summary>Gets or sets the whether the augmented dataset variant is requested.</summary>
    [JsonPropertyName("augmented")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Augmented
    {
        get; set;
    }

    /// <summary>Gets or sets the requested average node degree.</summary>
    [JsonPropertyName("average_degree")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? AverageDegree
    {
        get; set;
    }

    /// <summary>Gets or sets the requested average node degree.</summary>
    [JsonPropertyName("avg_degree")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? AvgDegree
    {
        get; set;
    }

    /// <summary>Gets or sets the average number of channels.</summary>
    [JsonPropertyName("avg_num_channels")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? AvgNumChannels
    {
        get; set;
    }

    /// <summary>Gets or sets the average number of nodes.</summary>
    [JsonPropertyName("avg_num_nodes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? AvgNumNodes
    {
        get; set;
    }

    /// <summary>Gets or sets the sizes of the graph blocks or communities.</summary>
    [JsonPropertyName("block_sizes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<int>? BlockSizes
    {
        get; set;
    }

    /// <summary>Gets or sets the name of the dataset case to select.</summary>
    [JsonPropertyName("case_name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CaseName
    {
        get; set;
    }

    /// <summary>Gets or sets the dataset category selection.</summary>
    [JsonPropertyName("categories")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Categories
    {
        get; set;
    }

    /// <summary>Gets or sets the dataset category to select.</summary>
    [JsonPropertyName("category")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Category
    {
        get; set;
    }

    /// <summary>Gets or sets the dataset identifier or selection.</summary>
    [JsonPropertyName("dataset")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Dataset
    {
        get; set;
    }

    /// <summary>Gets or sets the depth parameter of the generated structure.</summary>
    [JsonPropertyName("depth")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Depth
    {
        get; set;
    }

    /// <summary>Gets or sets the probability of an edge in graph generation.</summary>
    [JsonPropertyName("edge_prob")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? EdgeProb
    {
        get; set;
    }

    /// <summary>Gets or sets the edge probabilities supplied to the graph generator.</summary>
    [JsonPropertyName("edge_probs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<List<double>>? EdgeProbs
    {
        get; set;
    }

    /// <summary>Gets or sets the feature selection option for the dataset.</summary>
    [JsonPropertyName("feature")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Feature
    {
        get; set;
    }

    /// <summary>Gets or sets the identifier of the graph generation method.</summary>
    [JsonPropertyName("graph_generator")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? GraphGenerator
    {
        get; set;
    }

    /// <summary>Gets or sets the additional arguments supplied to the graph generator.</summary>
    [JsonPropertyName("graph_generator_kwargs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DatasetGraphGeneratorKwargs? GraphGeneratorKwargs
    {
        get; set;
    }

    /// <summary>Gets or sets the group selection for the dataset.</summary>
    [JsonPropertyName("group")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Group
    {
        get; set;
    }

    /// <summary>Gets or sets the height parameter supplied to the dataset generator.</summary>
    [JsonPropertyName("height")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Height
    {
        get; set;
    }

    /// <summary>Gets or sets the whether a heterogeneous graph representation is requested.</summary>
    [JsonPropertyName("hetero")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Hetero
    {
        get; set;
    }

    /// <summary>Gets or sets the requested graph homophily parameter.</summary>
    [JsonPropertyName("homophily")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Homophily
    {
        get; set;
    }

    /// <summary>Gets or sets the maximum path length for the graph dataset.</summary>
    [JsonPropertyName("max_path_length")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxPathLength
    {
        get; set;
    }

    /// <summary>Gets or sets the identifier of the graph motif generator.</summary>
    [JsonPropertyName("motif_generator")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? MotifGenerator
    {
        get; set;
    }

    /// <summary>Gets or sets the name associated with this configuration or output.</summary>
    [JsonPropertyName("name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Name
    {
        get; set;
    }

    /// <summary>Gets or sets the requested node homophily ratio.</summary>
    [JsonPropertyName("node_homophily_ratio")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? NodeHomophilyRatio
    {
        get; set;
    }

    /// <summary>Gets or sets the number of channels.</summary>
    [JsonPropertyName("num_channels")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumChannels
    {
        get; set;
    }

    /// <summary>Gets or sets the number of classes.</summary>
    [JsonPropertyName("num_classes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumClasses
    {
        get; set;
    }

    /// <summary>Gets or sets the number of edge types.</summary>
    [JsonPropertyName("num_edge_types")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumEdgeTypes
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

    /// <summary>Gets or sets the number of graphs.</summary>
    [JsonPropertyName("num_graphs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumGraphs
    {
        get; set;
    }

    /// <summary>Gets or sets the number of groups.</summary>
    [JsonPropertyName("num_groups")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumGroups
    {
        get; set;
    }

    /// <summary>Gets or sets the number of infected nodes in the generated dataset.</summary>
    [JsonPropertyName("num_infected_nodes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumInfectedNodes
    {
        get; set;
    }

    /// <summary>Gets or sets the number of graph motifs.</summary>
    [JsonPropertyName("num_motifs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumMotifs
    {
        get; set;
    }

    /// <summary>Gets or sets the number of node types.</summary>
    [JsonPropertyName("num_node_types")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumNodeTypes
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

    /// <summary>Gets or sets the number of nodes per class.</summary>
    [JsonPropertyName("num_nodes_per_class")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NumNodesPerClass
    {
        get; set;
    }

    /// <summary>Gets or sets the dataset pair selection.</summary>
    [JsonPropertyName("pair")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Pair
    {
        get; set;
    }

    /// <summary>Gets or sets the partiality option for the dataset.</summary>
    [JsonPropertyName("partiality")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Partiality
    {
        get; set;
    }

    /// <summary>Gets or sets the preprocessing option supplied to the dataset loader.</summary>
    [JsonPropertyName("preprocess")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Preprocess
    {
        get; set;
    }

    /// <summary>Gets or sets the root path supplied to the dataset loader.</summary>
    [JsonPropertyName("root")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Root
    {
        get; set;
    }

    /// <summary>Gets or sets the dataset setting to select.</summary>
    [JsonPropertyName("setting")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Setting
    {
        get; set;
    }

    /// <summary>Gets or sets the dataset size selection.</summary>
    [JsonPropertyName("size")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Size
    {
        get; set;
    }

    /// <summary>Gets or sets the dataset split selection.</summary>
    [JsonPropertyName("split")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Split
    {
        get; set;
    }

    /// <summary>Gets or sets the dataset subset selection.</summary>
    [JsonPropertyName("subset")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Subset
    {
        get; set;
    }

    /// <summary>Gets or sets the task selection for the dataset.</summary>
    [JsonPropertyName("task")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Task
    {
        get; set;
    }

    /// <summary>Gets or sets the area selected for testing.</summary>
    [JsonPropertyName("test_area")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? TestArea
    {
        get; set;
    }

    /// <summary>Gets or sets the name of the tokenizer selected for the dataset.</summary>
    [JsonPropertyName("tokenizer_name")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? TokenizerName
    {
        get; set;
    }

    /// <summary>Gets or sets the whether the training partition is requested.</summary>
    [JsonPropertyName("train")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Train
    {
        get; set;
    }

    /// <summary>Gets or sets the whether node attributes are included.</summary>
    [JsonPropertyName("use_node_attr")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? UseNodeAttr
    {
        get; set;
    }

    /// <summary>Gets or sets the whether the PCST option is enabled for graph processing.</summary>
    [JsonPropertyName("use_pcst")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? UsePcst
    {
        get; set;
    }

    /// <summary>Gets or sets the width parameter supplied to the dataset generator.</summary>
    [JsonPropertyName("width")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Width
    {
        get; set;
    }
}