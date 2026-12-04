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

    /// <summary>Contains the published input configuration for OPTICS jobs.</summary>
    public sealed class OPTICSPublishedInputModel : ParallelModelClusterPublishedInputModel<OPTICSPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for OPTICS jobs.</summary>
    public sealed class OPTICSPublishedClassifierParamsModel
    {
        /// <summary>Gets the minimum sample count used by the clustering algorithm.</summary>
        [JsonPropertyName("min_samples")]
        public required int MinSamples { get; init; }

        /// <summary>Gets the minimum size of a cluster.</summary>
        [JsonPropertyName("min_cluster_size")]
        public required int MinClusterSize { get; init; }

        /// <summary>Gets the steepness threshold used by OPTICS cluster extraction.</summary>
        [JsonPropertyName("xi")]
        public required double Xi { get; init; }
    }
}
