using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents the response to submission of a SpectralClustering job.</summary>
    public sealed class SpectralClusteringJobSendResponseModel : ParallelModelClusterJobSendResponseModel<SpectralClusteringPublishedInputModel>
    {
    }

    /// <summary>Contains the published input configuration for SpectralClustering jobs.</summary>
    public sealed class SpectralClusteringPublishedInputModel : ParallelModelClusterPublishedInputModel<SpectralClusteringPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for SpectralClustering jobs.</summary>
    public sealed class SpectralClusteringPublishedClassifierParamsModel
    {
        /// <summary>Gets the requested number of clusters or cluster-count configuration.</summary>
        [JsonPropertyName("n_clusters")]
        public required int NClusters { get; init; }
    }
}
