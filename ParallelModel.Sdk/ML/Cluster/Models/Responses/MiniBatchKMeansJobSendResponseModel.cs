using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Inferred from the SDK request contract and the shared send response shape; no send JSON was supplied for this algorithm.</summary>
    public sealed class MiniBatchKMeansJobSendResponseModel : ParallelModelClusterJobSendResponseModel<MiniBatchKMeansPublishedInputModel>
    {
    }

    /// <summary>Contains the published input configuration for MiniBatchKMeans jobs.</summary>
    public sealed class MiniBatchKMeansPublishedInputModel : ParallelModelClusterPublishedTrainTestInputModel<MiniBatchKMeansPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for MiniBatchKMeans jobs.</summary>
    public sealed class MiniBatchKMeansPublishedClassifierParamsModel
    {
        /// <summary>Gets the requested number of clusters or cluster-count configuration.</summary>
        [JsonPropertyName("n_clusters")]
        public required int NClusters { get; init; }
    }
}
