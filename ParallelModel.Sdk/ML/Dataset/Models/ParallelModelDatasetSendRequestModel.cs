using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

/// <summary>Represents a ParallelModel dataset job submission request.</summary>
/// <typeparam name="TAlgorithmParams">The type of the dataset algorithm parameters.</typeparam>
public sealed class ParallelModelDatasetSendRequestModel<TAlgorithmParams>
    where TAlgorithmParams : class
{
    /// <summary>Gets or sets the input configuration associated with the job.</summary>
    [JsonPropertyName("input")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public InputModel? Input
    {
        get; set;
    }

    /// <summary>Gets or sets the requested job timeout, in seconds.</summary>
    [JsonPropertyName("request_timeout_seconds")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? RequestTimeoutSeconds
    {
        get; set;
    }

    /// <summary>Gets or sets the output configuration or published output metadata associated with the job.</summary>
    [JsonPropertyName("output")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public OutputModel? Output
    {
        get; set;
    }

    /// <summary>Contains the dataset source and algorithm configuration.</summary>
    public sealed class InputModel
    {
        /// <summary>Gets or sets the identifier of the dataset algorithm.</summary>
        [JsonPropertyName("algorithm_type")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? AlgorithmType
        {
            get; set;
        }

        /// <summary>Gets or sets the identifier of the dataset package or library.</summary>
        [JsonPropertyName("package_type")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? PackageType
        {
            get; set;
        }

        /// <summary>Gets or sets the parameters supplied to the selected dataset algorithm.</summary>
        [JsonPropertyName("algorithm_params")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TAlgorithmParams? AlgorithmParams
        {
            get; set;
        }

        /// <summary>Gets or sets the whether network access is permitted for dataset acquisition.</summary>
        [JsonPropertyName("allow_network")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? AllowNetwork
        {
            get; set;
        }

        /// <summary>Gets or sets the identifier of the blob containing the input data.</summary>
        [JsonPropertyName("input_blob_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? InputBlobId
        {
            get; set;
        }

        /// <summary>Gets or sets the encryption key for the input blob.</summary>
        [JsonPropertyName("input_encryption_key")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? InputEncryptionKey
        {
            get; set;
        }
    }

    /// <summary>Contains the requested dataset output metadata.</summary>
    public sealed class OutputModel
    {
        /// <summary>Gets or sets the name associated with this configuration or output.</summary>
        [JsonPropertyName("name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Name
        {
            get; set;
        }

        /// <summary>Gets or sets the descriptive text for the output.</summary>
        [JsonPropertyName("description")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Description
        {
            get; set;
        }

        /// <summary>Gets or sets the record type designation for the output.</summary>
        [JsonPropertyName("record_type")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? RecordType
        {
            get; set;
        }

        /// <summary>Gets or sets the storage access tier for the output.</summary>
        [JsonPropertyName("access_tier")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? AccessTier
        {
            get; set;
        }

        /// <summary>Gets or sets the tags associated with the output.</summary>
        [JsonPropertyName("tags")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? Tags
        {
            get; set;
        }
    }
}