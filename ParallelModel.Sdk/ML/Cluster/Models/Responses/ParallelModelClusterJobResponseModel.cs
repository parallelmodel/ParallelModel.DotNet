using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public abstract class ParallelModelClusterJobResponseModel
    {
        [JsonPropertyName("start_time")]
        public required DateTimeOffset StartTime { get; init; }

        [JsonPropertyName("end_time")]
        public required DateTimeOffset EndTime { get; init; }

        [JsonPropertyName("elapsed_milliseconds")]
        public required double ElapsedMilliseconds { get; init; }
    }
}
