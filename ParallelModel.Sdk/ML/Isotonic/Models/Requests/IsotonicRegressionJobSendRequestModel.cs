using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Isotonic.Models.Requests
{
    /// <summary>Represents the submission request for an IsotonicRegression job.</summary>
    public sealed class IsotonicRegressionJobSendRequestModel : IParallelModelIsotonicSendRequest
    {
        /// <summary>Gets or sets the input data and algorithm configuration for the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required IsotonicRegressionInputModel Input
        {
            get; init;
        }

        /// <summary>Gets or sets the requested output artifact metadata.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelIsotonicOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets or sets the requested job timeout in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for IsotonicRegression.</summary>
        public sealed class IsotonicRegressionInputModel
        {
            /// <summary>Gets or sets the identifier of the blob containing training data.</summary>
            [JsonPropertyName("train_blob_id")]
            [Required]
            public required Guid TrainBlobId
            {
                get; init;
            }

            /// <summary>Gets or sets the identifier of the blob containing test data.</summary>
            [JsonPropertyName("test_blob_id")]
            [Required]
            public required Guid TestBlobId
            {
                get; init;
            }

            /// <summary>Gets or sets the identifier of the estimator or algorithm to execute.</summary>
            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType
            {
                get; init;
            }

            /// <summary>Gets or sets the algorithm-specific estimator parameters.</summary>
            [JsonPropertyName("classifier_params")]
            [Required]
            public required IsotonicRegressionClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            /// <summary>Gets or sets the names of columns used as input features.</summary>
            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns
            {
                get; init;
            }

            /// <summary>Gets or sets the format of the input or reported dataset file.</summary>
            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            /// <summary>Gets or sets the name of the target column used for supervised learning.</summary>
            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn
            {
                get; init;
            }
        }

        /// <summary>Contains the algorithm parameters for IsotonicRegressionClassifier.</summary>
        public sealed class IsotonicRegressionClassifierParamsModel
        {
            /// <summary>Gets or sets whether the fitted isotonic relationship is increasing.</summary>
            [JsonPropertyName("increasing")]
            public bool Increasing
            {
                get; init;
            }

            /// <summary>Gets or sets the policy for predictions outside the fitted isotonic input range.</summary>
            [JsonPropertyName("out_of_bounds")]
            [Required]
            public required string OutOfBounds
            {
                get; init;
            }
        }
    }
}
