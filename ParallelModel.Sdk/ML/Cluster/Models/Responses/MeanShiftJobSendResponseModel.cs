using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public sealed class MeanShiftJobSendResponseModel : ParallelModelClusterJobSendResponseModel<MeanShiftPublishedInputModel>
    {
    }

    public sealed class MeanShiftPublishedInputModel : ParallelModelClusterPublishedTrainTestInputModel<MeanShiftPublishedClassifierParamsModel>
    {
    }

    public sealed class MeanShiftPublishedClassifierParamsModel
    {
        [JsonPropertyName("bandwidth")]
        public required double Bandwidth { get; init; }

        [JsonPropertyName("cluster_all")]
        public required bool ClusterAll { get; init; }
    }
}
