using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents the response to submission of an AffinityPropagation job.</summary>
    public sealed class AffinityPropagationJobSendResponseModel : ParallelModelClusterJobSendResponseModel<AffinityPropagationPublishedInputModel>
    {
    }

    /// <summary>Contains the published input configuration for AffinityPropagation jobs.</summary>
    public sealed class AffinityPropagationPublishedInputModel : ParallelModelClusterPublishedTrainTestInputModel<AffinityPropagationPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for AffinityPropagation jobs.</summary>
    public sealed class AffinityPropagationPublishedClassifierParamsModel
    {
        /// <summary>Gets the damping factor used by affinity propagation.</summary>
        [JsonPropertyName("damping")]
        public required double Damping { get; init; }

        /// <summary>Gets the maximum number of iterations.</summary>
        [JsonPropertyName("max_iter")]
        public required int MaxIter { get; init; }
    }
}
