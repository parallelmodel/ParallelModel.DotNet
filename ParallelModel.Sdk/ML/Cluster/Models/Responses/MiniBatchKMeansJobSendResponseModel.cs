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

    public sealed class MiniBatchKMeansPublishedInputModel : ParallelModelClusterPublishedTrainTestInputModel<MiniBatchKMeansPublishedClassifierParamsModel>
    {
    }

    public sealed class MiniBatchKMeansPublishedClassifierParamsModel
    {
        [JsonPropertyName("n_clusters")]
        public required int NClusters { get; init; }
    }
}
