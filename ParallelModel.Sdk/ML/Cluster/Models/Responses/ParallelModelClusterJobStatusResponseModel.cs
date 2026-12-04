using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents the reported status of a ParallelModel cluster job.</summary>
    public sealed class ParallelModelClusterJobStatusResponseModel : ParallelModelClusterJobResponseModel
    {
        /// <summary>Gets the identifier of the job.</summary>
        [JsonPropertyName("job_id")]
        public required Guid JobId { get; init; }

        /// <summary>Gets the job or operation status reported by the service.</summary>
        [JsonPropertyName("status")]
        public required string Status { get; init; }

        /// <summary>Gets the messaging topic associated with the job.</summary>
        [JsonPropertyName("topic")]
        public required string Topic { get; init; }

        /// <summary>Gets the messaging subscription associated with the job.</summary>
        [JsonPropertyName("subscription")]
        public required string Subscription { get; init; }

        /// <summary>Gets the reason associated with a dead-lettered message, when reported.</summary>
        [JsonPropertyName("dead_letter_reason")]
        public string? DeadLetterReason { get; init; }

        /// <summary>Gets the error description associated with a dead-lettered message, when reported.</summary>
        [JsonPropertyName("dead_letter_error_description")]
        public string? DeadLetterErrorDescription { get; init; }
    }
}
