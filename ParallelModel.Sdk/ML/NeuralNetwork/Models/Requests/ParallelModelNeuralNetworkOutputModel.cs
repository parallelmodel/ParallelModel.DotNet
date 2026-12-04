using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.NeuralNetwork.Models.Requests
{
    /// <summary>Contains output metadata requested for ParallelModel neural network jobs.</summary>
    public sealed class ParallelModelNeuralNetworkOutputModel
    {
        /// <summary>Gets or sets the name associated with this configuration or output.</summary>
        [JsonPropertyName("name")]
        [Required]
        public required string Name
        {
            get; init;
        }

        /// <summary>Gets or sets the optional description associated with the output.</summary>
        [JsonPropertyName("description")]
        public string? Description
        {
            get; init;
        }

        /// <summary>Gets or sets the record type designation for the output.</summary>
        [JsonPropertyName("record_type")]
        public string RecordType { get; init; } = "Generic";

        /// <summary>Gets or sets the storage access tier for the output.</summary>
        [JsonPropertyName("access_tier")]
        public string AccessTier { get; init; } = "Hot";

        /// <summary>Gets or sets the tags associated with the output.</summary>
        [JsonPropertyName("tags")]
        public List<string> Tags { get; init; } = [];

        /// <summary>Gets or sets the version of the artifact contract recorded in the output.</summary>
        [JsonPropertyName("artifact_contract_version")]
        public string ArtifactContractVersion { get; init; } = "2.0";
    }
}