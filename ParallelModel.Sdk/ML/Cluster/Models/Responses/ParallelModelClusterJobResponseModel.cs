using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Provides common timing information for ParallelModel cluster job responses.</summary>
    public abstract class ParallelModelClusterJobResponseModel
    {
        /// <summary>Gets the reported start timestamp of the operation.</summary>
        [JsonPropertyName("start_time")]
        public required DateTimeOffset StartTime { get; init; }

        /// <summary>Gets the reported end timestamp of the operation.</summary>
        [JsonPropertyName("end_time")]
        public required DateTimeOffset EndTime { get; init; }

        /// <summary>Gets the elapsed time reported by the service, in milliseconds.</summary>
        [JsonPropertyName("elapsed_milliseconds")]
        public required double ElapsedMilliseconds { get; init; }
    }
}
