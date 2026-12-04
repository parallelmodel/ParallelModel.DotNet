using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public sealed class AgglomerativeClusteringJobSendResponseModel : ParallelModelClusterJobSendResponseModel<AgglomerativeClusteringPublishedInputModel>
    {
    }

    public sealed class AgglomerativeClusteringPublishedInputModel : ParallelModelClusterPublishedInputModel<AgglomerativeClusteringPublishedClassifierParamsModel>
    {
    }

    public sealed class AgglomerativeClusteringPublishedClassifierParamsModel
    {
        [JsonPropertyName("n_clusters")]
        public required int NClusters { get; init; }
    }
}
