using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

/// <summary>Contains optional parameters for scikit-learn dataset loading and generation.</summary>
public sealed class ScikitLearnDatasetAlgorithmParams
{
    /// <summary>Gets or sets the whether samples without labels are allowed.</summary>
    [JsonPropertyName("allow_unlabeled")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? AllowUnlabeled
    {
        get; set;
    }

    /// <summary>Gets or sets the alpha parameter for the selected algorithm.</summary>
    [JsonPropertyName("alpha")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Alpha
    {
        get; set;
    }

    /// <summary>Gets or sets the number of cluster centers to generate.</summary>
    [JsonPropertyName("centers")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Centers
    {
        get; set;
    }

    /// <summary>Gets or sets the standard deviation of generated clusters.</summary>
    [JsonPropertyName("cluster_std")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? ClusterStd
    {
        get; set;
    }

    /// <summary>Gets or sets the whether the generated regression coefficients are requested.</summary>
    [JsonPropertyName("coef")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Coef
    {
        get; set;
    }

    /// <summary>Gets or sets the identifier of the requested dataset in the source service.</summary>
    [JsonPropertyName("data_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? DataId
    {
        get; set;
    }

    /// <summary>Gets or sets the delay parameter supplied to the dataset algorithm.</summary>
    [JsonPropertyName("delay")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Delay
    {
        get; set;
    }

    /// <summary>Gets or sets the effective rank of the generated matrix.</summary>
    [JsonPropertyName("effective_rank")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? EffectiveRank
    {
        get; set;
    }

    /// <summary>Gets or sets the factor parameter supplied to the selected dataset algorithm.</summary>
    [JsonPropertyName("factor")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Factor
    {
        get; set;
    }

    /// <summary>Gets or sets the fraction of samples whose class labels are randomly assigned.</summary>
    [JsonPropertyName("flip_y")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? FlipY
    {
        get; set;
    }

    /// <summary>Gets or sets the number of classes.</summary>
    [JsonPropertyName("n_classes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NClasses
    {
        get; set;
    }

    /// <summary>Gets or sets the requested number of clusters or cluster-count configuration.</summary>
    [JsonPropertyName("n_clusters")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? NClusters
    {
        get; set;
    }

    /// <summary>Gets or sets the number of clusters generated per class.</summary>
    [JsonPropertyName("n_clusters_per_class")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NClustersPerClass
    {
        get; set;
    }

    /// <summary>Gets or sets the number of components to generate or retain.</summary>
    [JsonPropertyName("n_components")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NComponents
    {
        get; set;
    }

    /// <summary>Gets or sets the number of dimensions.</summary>
    [JsonPropertyName("n_dim")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NDim
    {
        get; set;
    }

    /// <summary>Gets or sets the number of features to generate.</summary>
    [JsonPropertyName("n_features")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NFeatures
    {
        get; set;
    }

    /// <summary>Gets or sets the number of informative features.</summary>
    [JsonPropertyName("n_informative")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NInformative
    {
        get; set;
    }

    /// <summary>Gets or sets the number of labels parameter for multilabel data generation.</summary>
    [JsonPropertyName("n_labels")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NLabels
    {
        get; set;
    }

    /// <summary>Gets or sets the number of nonzero coefficients.</summary>
    [JsonPropertyName("n_nonzero_coefs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NNonzeroCoefs
    {
        get; set;
    }

    /// <summary>Gets or sets the number of redundant features.</summary>
    [JsonPropertyName("n_redundant")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NRedundant
    {
        get; set;
    }

    /// <summary>Gets or sets the number of repeated features.</summary>
    [JsonPropertyName("n_repeated")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NRepeated
    {
        get; set;
    }

    /// <summary>Gets or sets the number of retries allowed by the dataset algorithm.</summary>
    [JsonPropertyName("n_retries")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NRetries
    {
        get; set;
    }

    /// <summary>Gets or sets the number of samples to generate.</summary>
    [JsonPropertyName("n_samples")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NSamples
    {
        get; set;
    }

    /// <summary>Gets or sets the number of regression targets.</summary>
    [JsonPropertyName("n_targets")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NTargets
    {
        get; set;
    }

    /// <summary>Gets or sets the noise parameter supplied to the dataset generator.</summary>
    [JsonPropertyName("noise")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Noise
    {
        get; set;
    }

    /// <summary>Gets or sets the whether normalization is requested.</summary>
    [JsonPropertyName("normalize")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Normalize
    {
        get; set;
    }

    /// <summary>Gets or sets the whether the ten-percent dataset variant is requested.</summary>
    [JsonPropertyName("percent10")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Percent10
    {
        get; set;
    }

    /// <summary>Gets or sets the random state used to control randomized operations.</summary>
    [JsonPropertyName("random_state")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? RandomState
    {
        get; set;
    }

    /// <summary>Gets or sets the parts of the source documents to remove during dataset loading.</summary>
    [JsonPropertyName("remove")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Remove
    {
        get; set;
    }

    /// <summary>Gets or sets the whether generated cluster centers are requested.</summary>
    [JsonPropertyName("return_centers")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ReturnCenters
    {
        get; set;
    }

    /// <summary>Gets or sets the whether the scaled dataset variant is requested.</summary>
    [JsonPropertyName("scaled")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Scaled
    {
        get; set;
    }

    /// <summary>Gets or sets the requested dimensions of the generated data.</summary>
    [JsonPropertyName("shape")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<int>? Shape
    {
        get; set;
    }

    /// <summary>Gets or sets the dataset subset selection.</summary>
    [JsonPropertyName("subset")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Subset
    {
        get; set;
    }

    /// <summary>Gets or sets the relative importance of the low-rank matrix's noisy tail.</summary>
    [JsonPropertyName("tail_strength")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? TailStrength
    {
        get; set;
    }
}