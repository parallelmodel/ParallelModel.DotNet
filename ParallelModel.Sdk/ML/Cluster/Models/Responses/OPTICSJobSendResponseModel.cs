using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Inferred from the SDK request contract and the shared send response shape; no send JSON was supplied for this algorithm.</summary>
    public sealed class OPTICSJobSendResponseModel : ParallelModelClusterJobSendResponseModel<OPTICSPublishedInputModel>
    {
    }

    public sealed class OPTICSPublishedInputModel : ParallelModelClusterPublishedInputModel<OPTICSPublishedClassifierParamsModel>
    {
    }

    public sealed class OPTICSPublishedClassifierParamsModel
    {
        [JsonPropertyName("min_samples")]
        public required int MinSamples { get; init; }

        [JsonPropertyName("min_cluster_size")]
        public required int MinClusterSize { get; init; }

        [JsonPropertyName("xi")]
        public required double Xi { get; init; }
    }
}
