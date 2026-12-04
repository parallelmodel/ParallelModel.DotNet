using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Ensemble.Models.Requests
{
    /// <summary>Represents the submission request for a BaggingClassifier job.</summary>
    public sealed class BaggingClassifierJobSendRequestModel : IParallelModelEnsembleSendRequest
    {
        /// <summary>Gets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required BaggingClassifierInputModel Input
        {
            get; init;
        }

        /// <summary>Gets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelEnsembleOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 1800;

        /// <summary>Contains the input data and algorithm configuration for BaggingClassifier.</summary>
        public sealed class BaggingClassifierInputModel : IValidatableObject
        {
            /// <summary>Gets the identifier of the blob containing training data.</summary>
            [JsonPropertyName("train_blob_id")]
            public required Guid TrainBlobId
            {
                get; init;
            }

            /// <summary>Gets the identifier of the blob containing test data.</summary>
            [JsonPropertyName("test_blob_id")]
            public required Guid TestBlobId
            {
                get; init;
            }

            /// <summary>Gets the format of the input or reported dataset file.</summary>
            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            /// <summary>Gets the data type designation supplied to the job.</summary>
            [JsonPropertyName("data_type")]
            [Required]
            public required string DataType
            {
                get; init;
            }

            /// <summary>Gets the names of columns used as input features.</summary>
            [JsonPropertyName("feature_columns")]
            [Required]
            [MinLength(1)]
            public required List<string> FeatureColumns
            {
                get; init;
            }

            /// <summary>Gets the identifier of the estimator or algorithm to execute.</summary>
            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType
            {
                get; init;
            }

            /// <summary>Gets the algorithm-specific estimator parameters.</summary>
            [JsonPropertyName("classifier_params")]
            [Required]
            public required BaggingClassifierClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            /// <summary>Gets the whether graph or plot generation is requested.</summary>
            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
            {
                get; init;
            }

            /// <summary>Gets the name of the target column used for supervised learning.</summary>
            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn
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

                if (!string.Equals(ClassifierType, "BaggingClassifier", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only BaggingClassifier is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }

                if (FeatureColumns is not null && FeatureColumns.Any(string.IsNullOrWhiteSpace))
                {
                    yield return new ValidationResult(
                        "feature_columns must contain valid column names.",
                        [nameof(FeatureColumns)]);
                }

                if (string.IsNullOrWhiteSpace(TargetColumn))
                {
                    yield return new ValidationResult(
                        "target_column must not be empty.",
                        [nameof(TargetColumn)]);
                }
            }
        }

        /// <summary>Contains the algorithm-specific estimator parameters for BaggingClassifier.</summary>
        public sealed class BaggingClassifierClassifierParamsModel
        {
            /// <summary>Gets the number of estimators in the ensemble.</summary>
            [JsonPropertyName("n_estimators")]
            public required int NEstimators
            {
                get; init;
            }

            /// <summary>Gets the number or fraction of samples used by the estimator, as represented by the declared value.</summary>
            [JsonPropertyName("max_samples")]
            public required double MaxSamples
            {
                get; init;
            }

            /// <summary>Gets the configuration of the base estimator.</summary>
            [JsonPropertyName("estimator")]
            public required BaggingClassifierClassifierParamsEstimatorModel Estimator
            {
                get; init;
            }
        }

        /// <summary>Contains the estimator configuration for BaggingClassifier.</summary>
        public sealed class BaggingClassifierClassifierParamsEstimatorModel
        {
            /// <summary>Gets the name assigned to the estimator within the ensemble.</summary>
            [JsonPropertyName("name")]
            public required string Name
            {
                get; init;
            }

            /// <summary>Gets the identifier of the estimator type.</summary>
            [JsonPropertyName("estimator_type")]
            public required string EstimatorType
            {
                get; init;
            }

            /// <summary>Gets the parameters of the configured estimator.</summary>
            [JsonPropertyName("estimator_params")]
            public required BaggingClassifierClassifierParamsEstimatorEstimatorParamsModel EstimatorParams
            {
                get; init;
            }
        }

        /// <summary>Contains parameters for the base estimator used by BaggingClassifier.</summary>
        public sealed class BaggingClassifierClassifierParamsEstimatorEstimatorParamsModel
        {
            /// <summary>Gets the maximum depth of an estimator tree.</summary>
            [JsonPropertyName("max_depth")]
            public required int MaxDepth
            {
                get; init;
            }
        }
    }
}
