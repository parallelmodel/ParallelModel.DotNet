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
        /// <summary>Gets the reported start timestamp of the operation.</summary>
        [JsonPropertyName("start_time")]
        public DateTimeOffset? StartTime { get; init; }

        /// <summary>Gets the reported end timestamp of the operation.</summary>
        [JsonPropertyName("end_time")]
        public DateTimeOffset? EndTime { get; init; }

        /// <summary>Gets the elapsed time reported by the service, in milliseconds.</summary>
        [JsonPropertyName("elapsed_milliseconds")]
        public double? ElapsedMilliseconds { get; init; }

        /// <summary>Gets the identifier of the job.</summary>
        [JsonPropertyName("job_id")]
        public Guid? JobId { get; init; }

        /// <summary>Gets the identifier of the associated blob.</summary>
        [JsonPropertyName("blob_id")]
        public Guid? BlobId { get; init; }

        /// <summary>Gets the name of the associated file.</summary>
        [JsonPropertyName("file_name")]
        public string? FileName { get; init; }

        /// <summary>Gets the additional JSON properties not represented by the explicitly declared response fields.</summary>
        [JsonExtensionData]
        public Dictionary<string, JsonElement>? AdditionalData { get; init; }
    }
}
