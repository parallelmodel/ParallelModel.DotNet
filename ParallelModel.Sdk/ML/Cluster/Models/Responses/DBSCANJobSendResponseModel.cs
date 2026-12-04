using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents the response to submission of a DBSCAN job.</summary>
    public sealed class DBSCANJobSendResponseModel : ParallelModelClusterJobSendResponseModel<DBSCANPublishedInputModel>
    {
    }

    /// <summary>Contains the published input configuration for DBSCAN jobs.</summary>
    public sealed class DBSCANPublishedInputModel : ParallelModelClusterPublishedInputModel<DBSCANPublishedClassifierParamsModel>
    {
    }

    /// <summary>Contains the published estimator parameters for DBSCAN jobs.</summary>
    public sealed class DBSCANPublishedClassifierParamsModel
    {
        /// <summary>Gets the neighborhood distance threshold used by DBSCAN.</summary>
        [JsonPropertyName("eps")]
        public required double Eps { get; init; }

        /// <summary>Gets the minimum sample count used by the clustering algorithm.</summary>
        [JsonPropertyName("min_samples")]
        public required int MinSamples { get; init; }
    }
}
