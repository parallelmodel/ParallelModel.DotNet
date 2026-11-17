using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

public sealed class ParallelModelDatasetSendRequestModel<TAlgorithmParams>
    where TAlgorithmParams : class
{
    [JsonPropertyName("input")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public InputModel? Input
    {
        get; set;
    }

    [JsonPropertyName("request_timeout_seconds")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? RequestTimeoutSeconds
    {
        get; set;
    }

    [JsonPropertyName("output")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OutputModel? Output
    {
        get; set;
    }

    public sealed class InputModel
    {
        [JsonPropertyName("algorithm_type")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? AlgorithmType
        {
            get; set;
        }

        [JsonPropertyName("package_type")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? PackageType
        {
            get; set;
        }

        [JsonPropertyName("algorithm_params")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TAlgorithmParams? AlgorithmParams
        {
            get; set;
        }

        [JsonPropertyName("allow_network")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? AllowNetwork
        {
            get; set;
        }

        [JsonPropertyName("input_blob_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? InputBlobId
        {
            get; set;
        }

        [JsonPropertyName("input_encryption_key")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? InputEncryptionKey
        {
            get; set;
        }
    }

    public sealed class OutputModel
    {
        [JsonPropertyName("name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Name
        {
            get; set;
        }

        [JsonPropertyName("description")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Description
        {
            get; set;
        }

        [JsonPropertyName("record_type")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? RecordType
        {
            get; set;
        }

        [JsonPropertyName("access_tier")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? AccessTier
        {
            get; set;
        }

        [JsonPropertyName("tags")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? Tags
        {
            get; set;
        }
    }
}