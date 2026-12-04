using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents the response to submission of a Birch job.</summary>
    public sealed class BirchJobSendResponseModel : ParallelModelClusterJobSendResponseModel<BirchPublishedInputModel>
    {
    }

    /// <summary>Contains the published input configuration for Birch jobs.</summary>
    public sealed class BirchPublishedInputModel : ParallelModelClusterPublishedTrainTestInputModel<BirchPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for Birch jobs.</summary>
    public sealed class BirchPublishedClassifierParamsModel
    {
        /// <summary>Gets the requested number of clusters or cluster-count configuration.</summary>
        [JsonPropertyName("n_clusters")]
        public required int NClusters { get; init; }
    }
}
