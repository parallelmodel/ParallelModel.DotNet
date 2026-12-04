using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents the response to submission of a HDBSCAN job.</summary>
    public sealed class HDBSCANJobSendResponseModel : ParallelModelClusterJobSendResponseModel<HDBSCANPublishedInputModel>
    {
    }

    /// <summary>Contains the published input configuration for HDBSCAN jobs.</summary>
    public sealed class HDBSCANPublishedInputModel : ParallelModelClusterPublishedInputModel<HDBSCANPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for HDBSCAN jobs.</summary>
    public sealed class HDBSCANPublishedClassifierParamsModel
    {
        /// <summary>Gets the minimum size of a cluster.</summary>
        [JsonPropertyName("min_cluster_size")]
        public required int MinClusterSize { get; init; }

        /// <summary>Gets the minimum sample count used by the clustering algorithm.</summary>
        [JsonPropertyName("min_samples")]
        public required int MinSamples { get; init; }
    }
}
