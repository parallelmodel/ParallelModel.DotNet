using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.NaiveBayes.Models.Requests
{
    /// <summary>Represents the submission request for a ComplementNB job.</summary>
    public sealed class ComplementNBJobSendRequestModel : IParallelModelNaiveBayesSendRequest, IValidatableObject
    {
        /// <summary>Gets or sets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required ComplementNBInputModel Input
        {
            get; init;
        }

        /// <summary>Gets or sets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelNaiveBayesOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets or sets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Checks the input configuration for validation errors.</summary>
        /// <param name="validationContext">The context in which validation is performed.</param>
        /// <returns>The validation errors identified in the input configuration.</returns>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(Input.TargetColumn))
            {
                yield return new ValidationResult(
                    "target_column must not be empty.",
                    [nameof(Input.TargetColumn)]);
            }
        }

        /// <summary>Contains the input data and algorithm configuration for ComplementNB.</summary>
        public sealed class ComplementNBInputModel : IValidatableObject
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

            /// <summary>Gets or sets the name of the target column used for supervised learning.</summary>
            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn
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
            public required ComplementNBParamsModel ClassifierParams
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

                if (!string.Equals(ClassifierType, "ComplementNB", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only ComplementNB is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }
            }
        }

        /// <summary>Contains the algorithm parameters for ComplementNB.</summary>
        public sealed class ComplementNBParamsModel
        {
            /// <summary>Gets or sets the additive smoothing parameter for the estimator.</summary>
            [JsonPropertyName("alpha")]
            public required double Alpha
            {
                get; init;
            }

            /// <summary>Gets or sets whether input normalization is requested.</summary>
            [JsonPropertyName("norm")]
            public required bool Norm
            {
                get; init;
            }
        }
    }
}
