using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Isotonic.Models.Requests
{
    public sealed class IsotonicRegressionJobSendRequestModel : IParallelModelIsotonicSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required IsotonicRegressionInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelIsotonicOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class IsotonicRegressionInputModel
        {
            [JsonPropertyName("train_blob_id")]
            [Required]
            public required Guid TrainBlobId
            {
                get; init;
            }

            [JsonPropertyName("test_blob_id")]
            [Required]
            public required Guid TestBlobId
            {
                get; init;
            }

            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType
            {
                get; init;
            }

            [JsonPropertyName("classifier_params")]
            [Required]
            public required IsotonicRegressionClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns
            {
                get; init;
            }

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn
            {
                get; init;
            }
        }

        public sealed class IsotonicRegressionClassifierParamsModel
        {
            [JsonPropertyName("increasing")]
            public bool Increasing
            {
                get; init;
            }

            [JsonPropertyName("out_of_bounds")]
            [Required]
            public required string OutOfBounds
            {
                get; init;
            }
        }
    }
}
