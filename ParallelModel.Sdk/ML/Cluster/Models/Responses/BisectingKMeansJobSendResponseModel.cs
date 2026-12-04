using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents the response to submission of a BisectingKMeans job.</summary>
    public sealed class BisectingKMeansJobSendResponseModel : ParallelModelClusterJobSendResponseModel<BisectingKMeansPublishedInputModel>
    {
    }

    /// <summary>Contains the published input configuration for BisectingKMeans jobs.</summary>
    public sealed class BisectingKMeansPublishedInputModel : ParallelModelClusterPublishedTrainTestInputModel<BisectingKMeansPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for BisectingKMeans jobs.</summary>
    public sealed class BisectingKMeansPublishedClassifierParamsModel
    {
        /// <summary>Gets the requested number of clusters or cluster-count configuration.</summary>
        [JsonPropertyName("n_clusters")]
        public required int NClusters { get; init; }
    }
}
