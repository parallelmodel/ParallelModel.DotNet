using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public sealed class ParallelModelClusterPublishedOutputModel
    {
        [JsonPropertyName("name")]
        public required string Name { get; init; }

        [JsonPropertyName("description")]
        public string? Description { get; init; }

        [JsonPropertyName("record_type")]
        public required string RecordType { get; init; }

        [JsonPropertyName("access_tier")]
        public required string AccessTier { get; init; }

        [JsonPropertyName("tags")]
        public required List<string> Tags { get; init; }

        [JsonPropertyName("encryption_key")]
        public required string EncryptionKey { get; init; }

        [JsonPropertyName("artifact_contract_version")]
        public required string ArtifactContractVersion { get; init; }
    }
}
