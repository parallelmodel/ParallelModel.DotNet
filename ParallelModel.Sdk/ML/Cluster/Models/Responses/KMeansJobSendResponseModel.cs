using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Inferred from the SDK request contract and the shared send response shape; no send JSON was supplied for this algorithm.</summary>
    public sealed class KMeansJobSendResponseModel : ParallelModelClusterJobSendResponseModel<KMeansPublishedInputModel>
    {
    }

    /// <summary>Contains the published input configuration for KMeans jobs.</summary>
    public sealed class KMeansPublishedInputModel : ParallelModelClusterPublishedTrainTestInputModel<KMeansPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for KMeans jobs.</summary>
    public sealed class KMeansPublishedClassifierParamsModel
    {
        /// <summary>Gets the requested number of clusters or cluster-count configuration.</summary>
        [JsonPropertyName("n_clusters")]
        public required int NClusters { get; init; }
    }
}
