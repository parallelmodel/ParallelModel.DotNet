using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureExtraction.Models.Requests
{
    public sealed class ParallelModelFeatureExtractionOutputModel
    {
        [JsonPropertyName("name")]
        [Required]
        public required string Name
        {
            get; init;
        }

        [JsonPropertyName("description")]
        public string? Description
        {
            get; init;
        }

        [JsonPropertyName("record_type")]
        public string RecordType { get; init; } = "Generic";

        [JsonPropertyName("access_tier")]
        public string AccessTier { get; init; } = "Hot";

        [JsonPropertyName("tags")]
        public List<string> Tags { get; init; } = [];
    }
}
