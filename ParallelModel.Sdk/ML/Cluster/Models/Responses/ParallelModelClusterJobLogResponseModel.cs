using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents a log response for a ParallelModel cluster job.</summary>
    public sealed class ParallelModelClusterJobLogResponseModel : ParallelModelClusterJobResponseModel
    {
        /// <summary>Gets the timestamp associated with the log entry.</summary>
        [JsonPropertyName("timestamp")]
        public required DateTimeOffset Timestamp { get; init; }

        /// <summary>Gets the log entry content returned by the service.</summary>
        [JsonPropertyName("log")]
        public required string Log { get; init; }
    }
}
