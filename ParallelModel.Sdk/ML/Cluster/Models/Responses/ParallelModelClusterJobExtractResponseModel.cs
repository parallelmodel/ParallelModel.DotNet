using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>
    /// Provisional extract response. No successful extract JSON was supplied.
    /// Optional properties are unverified; AdditionalData preserves other fields.
    /// </summary>
    public sealed class ParallelModelClusterJobExtractResponseModel
    {
        [JsonPropertyName("start_time")]
        public DateTimeOffset? StartTime { get; init; }

        [JsonPropertyName("end_time")]
        public DateTimeOffset? EndTime { get; init; }

        [JsonPropertyName("elapsed_milliseconds")]
        public double? ElapsedMilliseconds { get; init; }

        [JsonPropertyName("job_id")]
        public Guid? JobId { get; init; }

        [JsonPropertyName("blob_id")]
        public Guid? BlobId { get; init; }

        [JsonPropertyName("file_name")]
        public string? FileName { get; init; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement>? AdditionalData { get; init; }
    }
}
