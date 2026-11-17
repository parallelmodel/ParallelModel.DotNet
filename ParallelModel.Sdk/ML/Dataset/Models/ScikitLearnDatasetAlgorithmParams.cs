using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

public sealed class ScikitLearnDatasetAlgorithmParams
{
    [JsonPropertyName("allow_unlabeled")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? AllowUnlabeled
    {
        get; set;
    }

    [JsonPropertyName("alpha")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Alpha
    {
        get; set;
    }

    [JsonPropertyName("centers")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Centers
    {
        get; set;
    }

    [JsonPropertyName("cluster_std")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? ClusterStd
    {
        get; set;
    }

    [JsonPropertyName("coef")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Coef
    {
        get; set;
    }

    [JsonPropertyName("data_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? DataId
    {
        get; set;
    }

    [JsonPropertyName("delay")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Delay
    {
        get; set;
    }

    [JsonPropertyName("effective_rank")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? EffectiveRank
    {
        get; set;
    }

    [JsonPropertyName("factor")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Factor
    {
        get; set;
    }

    [JsonPropertyName("flip_y")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? FlipY
    {
        get; set;
    }

    [JsonPropertyName("n_classes")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NClasses
    {
        get; set;
    }

    [JsonPropertyName("n_clusters")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? NClusters
    {
        get; set;
    }

    [JsonPropertyName("n_clusters_per_class")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NClustersPerClass
    {
        get; set;
    }

    [JsonPropertyName("n_components")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NComponents
    {
        get; set;
    }

    [JsonPropertyName("n_dim")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NDim
    {
        get; set;
    }

    [JsonPropertyName("n_features")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NFeatures
    {
        get; set;
    }

    [JsonPropertyName("n_informative")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NInformative
    {
        get; set;
    }

    [JsonPropertyName("n_labels")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NLabels
    {
        get; set;
    }

    [JsonPropertyName("n_nonzero_coefs")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NNonzeroCoefs
    {
        get; set;
    }

    [JsonPropertyName("n_redundant")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NRedundant
    {
        get; set;
    }

    [JsonPropertyName("n_repeated")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NRepeated
    {
        get; set;
    }

    [JsonPropertyName("n_retries")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NRetries
    {
        get; set;
    }

    [JsonPropertyName("n_samples")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NSamples
    {
        get; set;
    }

    [JsonPropertyName("n_targets")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? NTargets
    {
        get; set;
    }

    [JsonPropertyName("noise")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Noise
    {
        get; set;
    }

    [JsonPropertyName("normalize")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Normalize
    {
        get; set;
    }

    [JsonPropertyName("percent10")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Percent10
    {
        get; set;
    }

    [JsonPropertyName("random_state")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? RandomState
    {
        get; set;
    }

    [JsonPropertyName("remove")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Remove
    {
        get; set;
    }

    [JsonPropertyName("return_centers")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ReturnCenters
    {
        get; set;
    }

    [JsonPropertyName("scaled")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Scaled
    {
        get; set;
    }

    [JsonPropertyName("shape")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<int>? Shape
    {
        get; set;
    }

    [JsonPropertyName("subset")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Subset
    {
        get; set;
    }

    [JsonPropertyName("tail_strength")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? TailStrength
    {
        get; set;
    }
}