using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.GaussianProcess.Models.Requests
{
    /// <summary>Represents the submission request for a GaussianProcessRegressor job.</summary>
    public sealed class GaussianProcessRegressorJobSendRequestModel : IParallelModelGaussianProcessSendRequest
    {
        /// <summary>Gets or sets the input data and algorithm configuration for the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required GaussianProcessRegressorInputModel Input
        {
            get; init;
        }

        /// <summary>Gets or sets the requested output artifact metadata.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelGaussianProcessOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets or sets the requested job timeout in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for GaussianProcessRegressor.</summary>
        public sealed class GaussianProcessRegressorInputModel : IValidatableObject
        {
            /// <summary>Gets or sets the identifier of the blob containing training data.</summary>
            [JsonPropertyName("train_blob_id")]
            public required Guid TrainBlobId
            {
                get; init;
            }

            /// <summary>Gets or sets the identifier of the blob containing test data.</summary>
            [JsonPropertyName("test_blob_id")]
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
            public required GaussianProcessRegressorParamsModel ClassifierParams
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

            /// <summary>Gets or sets whether graph or plot generation is requested.</summary>
            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
            {
                get; init;
            }

            /// <summary>Checks the input configuration for validation errors.</summary>
            /// <param name="validationContext">The context in which validation is performed.</param>
            /// <returns>The validation errors identified in the input configuration.</returns>
            public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
            {
                if (TrainBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "train_blob_id must be a valid, non-empty GUID.",
                        [nameof(TrainBlobId)]);
                }

                if (TestBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "test_blob_id must be a valid, non-empty GUID.",
                        [nameof(TestBlobId)]);
                }

                if (!string.Equals(ClassifierType, "GaussianProcessRegressor", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only GaussianProcessRegressor is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }

                if (string.IsNullOrWhiteSpace(TargetColumn))
                {
                    yield return new ValidationResult(
                        "target_column must not be empty.",
                        [nameof(TargetColumn)]);
                }
            }
        }

        /// <summary>Contains the algorithm parameters for GaussianProcessRegressor.</summary>
        public sealed class GaussianProcessRegressorParamsModel
        {
            /// <summary>Gets or sets the configuration of the Gaussian process covariance kernel.</summary>
            [JsonPropertyName("kernel")]
            [Required]
            public required GaussianProcessRegressorKernelModel Kernel
            {
                get; init;
            }

            /// <summary>Gets or sets the noise variance added to the kernel diagonal during regression.</summary>
            [JsonPropertyName("alpha")]
            public required double Alpha
            {
                get; init;
            }

            /// <summary>Gets or sets whether target values are normalized during Gaussian process regression.</summary>
            [JsonPropertyName("normalize_y")]
            public required bool NormalizeY
            {
                get; init;
            }

            /// <summary>Gets or sets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            public required int RandomState
            {
                get; init;
            }
        }

        /// <summary>Contains the Gaussian process kernel configuration for GaussianProcessRegressor.</summary>
        public sealed class GaussianProcessRegressorKernelModel
        {
            /// <summary>Gets or sets the name of the Gaussian process kernel.</summary>
            [JsonPropertyName("name")]
            [Required]
            public required string Name
            {
                get; init;
            }

            /// <summary>Gets or sets the parameters associated with the configured estimator or kernel.</summary>
            [JsonPropertyName("params")]
            [Required]
            public required GaussianProcessRegressorKernelParamsModel Params
            {
                get; init;
            }
        }

        /// <summary>Contains the Gaussian process kernel parameters for GaussianProcessRegressor.</summary>
        public sealed class GaussianProcessRegressorKernelParamsModel
        {
            /// <summary>Gets or sets the length scale parameter of the Gaussian process kernel.</summary>
            [JsonPropertyName("length_scale")]
            public required double LengthScale
            {
                get; init;
            }
        }
    }
}
