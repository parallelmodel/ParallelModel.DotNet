using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents the response to submission of a MeanShift job.</summary>
    public sealed class MeanShiftJobSendResponseModel : ParallelModelClusterJobSendResponseModel<MeanShiftPublishedInputModel>
    {
    }

    /// <summary>Contains the published input configuration for MeanShift jobs.</summary>
    public sealed class MeanShiftPublishedInputModel : ParallelModelClusterPublishedTrainTestInputModel<MeanShiftPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for MeanShift jobs.</summary>
    public sealed class MeanShiftPublishedClassifierParamsModel
    {
        /// <summary>Gets the bandwidth used for mean shift clustering.</summary>
        [JsonPropertyName("bandwidth")]
        public required double Bandwidth { get; init; }

        /// <summary>Gets the whether all samples are assigned to a cluster.</summary>
        [JsonPropertyName("cluster_all")]
        public required bool ClusterAll { get; init; }
    }
}
