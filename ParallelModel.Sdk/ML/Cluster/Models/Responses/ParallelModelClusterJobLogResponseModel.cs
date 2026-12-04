using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public sealed class ParallelModelClusterJobLogResponseModel : ParallelModelClusterJobResponseModel
    {
        [JsonPropertyName("timestamp")]
        public required DateTimeOffset Timestamp { get; init; }

        [JsonPropertyName("log")]
        public required string Log { get; init; }
    }
}
