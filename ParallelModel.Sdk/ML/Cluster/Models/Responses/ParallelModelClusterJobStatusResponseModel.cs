using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public sealed class ParallelModelClusterJobStatusResponseModel : ParallelModelClusterJobResponseModel
    {
        [JsonPropertyName("job_id")]
        public required Guid JobId { get; init; }

        [JsonPropertyName("status")]
        public required string Status { get; init; }

        [JsonPropertyName("topic")]
        public required string Topic { get; init; }

        [JsonPropertyName("subscription")]
        public required string Subscription { get; init; }

        [JsonPropertyName("dead_letter_reason")]
        public string? DeadLetterReason { get; init; }

        [JsonPropertyName("dead_letter_error_description")]
        public string? DeadLetterErrorDescription { get; init; }
    }
}
