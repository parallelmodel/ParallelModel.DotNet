using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public sealed class SpectralClusteringJobSendResponseModel : ParallelModelClusterJobSendResponseModel<SpectralClusteringPublishedInputModel>
    {
    }

    public sealed class SpectralClusteringPublishedInputModel : ParallelModelClusterPublishedInputModel<SpectralClusteringPublishedClassifierParamsModel>
    {
    }

    public sealed class SpectralClusteringPublishedClassifierParamsModel
    {
        [JsonPropertyName("n_clusters")]
        public required int NClusters { get; init; }
    }
}
