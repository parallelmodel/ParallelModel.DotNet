using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents the response to submission of an AgglomerativeClustering job.</summary>
    public sealed class AgglomerativeClusteringJobSendResponseModel : ParallelModelClusterJobSendResponseModel<AgglomerativeClusteringPublishedInputModel>
    {
    }

    /// <summary>Contains the published input configuration for AgglomerativeClustering jobs.</summary>
    public sealed class AgglomerativeClusteringPublishedInputModel : ParallelModelClusterPublishedInputModel<AgglomerativeClusteringPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for AgglomerativeClustering jobs.</summary>
    public sealed class AgglomerativeClusteringPublishedClassifierParamsModel
    {
        /// <summary>Gets the requested number of clusters or cluster-count configuration.</summary>
        [JsonPropertyName("n_clusters")]
        public required int NClusters { get; init; }
    }
}
