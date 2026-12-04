using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public sealed class BirchJobSendResponseModel : ParallelModelClusterJobSendResponseModel<BirchPublishedInputModel>
    {
    }

    public sealed class BirchPublishedInputModel : ParallelModelClusterPublishedTrainTestInputModel<BirchPublishedClassifierParamsModel>
    {
    }

    public sealed class BirchPublishedClassifierParamsModel
    {
        [JsonPropertyName("n_clusters")]
        public required int NClusters { get; init; }
    }
}
