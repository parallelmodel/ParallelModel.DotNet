using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public sealed class HDBSCANJobSendResponseModel : ParallelModelClusterJobSendResponseModel<HDBSCANPublishedInputModel>
    {
    }

    public sealed class HDBSCANPublishedInputModel : ParallelModelClusterPublishedInputModel<HDBSCANPublishedClassifierParamsModel>
    {
    }

    public sealed class HDBSCANPublishedClassifierParamsModel
    {
        [JsonPropertyName("min_cluster_size")]
        public required int MinClusterSize { get; init; }

        [JsonPropertyName("min_samples")]
        public required int MinSamples { get; init; }
    }
}
