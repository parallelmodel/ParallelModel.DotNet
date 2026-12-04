using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Contains published output metadata for ParallelModel cluster jobs.</summary>
    public sealed class ParallelModelClusterPublishedOutputModel
    {
        /// <summary>Gets the name associated with this configuration or output.</summary>
        [JsonPropertyName("name")]
        public required string Name { get; init; }

        /// <summary>Gets the descriptive text for the output.</summary>
        [JsonPropertyName("description")]
        public string? Description { get; init; }

        /// <summary>Gets the record type designation for the output.</summary>
        [JsonPropertyName("record_type")]
        public required string RecordType { get; init; }

        /// <summary>Gets the storage access tier for the output.</summary>
        [JsonPropertyName("access_tier")]
        public required string AccessTier { get; init; }

        /// <summary>Gets the tags associated with the output.</summary>
        [JsonPropertyName("tags")]
        public required List<string> Tags { get; init; }

        /// <summary>Gets the encryption key associated with the output.</summary>
        [JsonPropertyName("encryption_key")]
        public required string EncryptionKey { get; init; }

        /// <summary>Gets the version of the artifact contract recorded in the output.</summary>
        [JsonPropertyName("artifact_contract_version")]
        public required string ArtifactContractVersion { get; init; }
    }
}
