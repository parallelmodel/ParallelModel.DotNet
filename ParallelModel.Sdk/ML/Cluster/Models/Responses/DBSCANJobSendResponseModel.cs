using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public sealed class DBSCANJobSendResponseModel : ParallelModelClusterJobSendResponseModel<DBSCANPublishedInputModel>
    {
    }

    public sealed class DBSCANPublishedInputModel : ParallelModelClusterPublishedInputModel<DBSCANPublishedClassifierParamsModel>
    {
    }

    public sealed class DBSCANPublishedClassifierParamsModel
    {
        [JsonPropertyName("eps")]
        public required double Eps { get; init; }

        [JsonPropertyName("min_samples")]
        public required int MinSamples { get; init; }
    }
}
