using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public sealed class AffinityPropagationJobSendResponseModel : ParallelModelClusterJobSendResponseModel<AffinityPropagationPublishedInputModel>
    {
    }

    public sealed class AffinityPropagationPublishedInputModel : ParallelModelClusterPublishedTrainTestInputModel<AffinityPropagationPublishedClassifierParamsModel>
    {
    }

    public sealed class AffinityPropagationPublishedClassifierParamsModel
    {
        [JsonPropertyName("damping")]
        public required double Damping { get; init; }

        [JsonPropertyName("max_iter")]
        public required int MaxIter { get; init; }
    }
}
