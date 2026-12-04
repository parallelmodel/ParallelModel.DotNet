using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Ensemble.Models.Requests
{
    /// <summary>Represents the submission request for a StackingRegressor job.</summary>
    public sealed class StackingRegressorJobSendRequestModel : IParallelModelEnsembleSendRequest
    {
        /// <summary>Gets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required StackingRegressorInputModel Input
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

        /// <summary>Contains the input data and algorithm configuration for StackingRegressor.</summary>
        public sealed class StackingRegressorInputModel : IValidatableObject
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
            public required StackingRegressorClassifierParamsModel ClassifierParams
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

                if (!string.Equals(ClassifierType, "StackingRegressor", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only StackingRegressor is supported.",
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

        /// <summary>Contains the algorithm-specific estimator parameters for StackingRegressor.</summary>
        public sealed class StackingRegressorClassifierParamsModel
        {
            /// <summary>Gets the collection of estimators supplied to the ensemble.</summary>
            [JsonPropertyName("estimators")]
            public required List<StackingRegressorClassifierParamsEstimatorModel> Estimators
            {
                get; init;
            }

            /// <summary>Gets the configuration of the final estimator used by the stacking ensemble.</summary>
            [JsonPropertyName("final_estimator")]
            public required StackingRegressorClassifierParamsEstimatorModel FinalEstimator
            {
                get; init;
            }

            /// <summary>Gets the cross-validation configuration expressed as an integer.</summary>
            [JsonPropertyName("cv")]
            public required int Cv
            {
                get; init;
            }

            /// <summary>Gets the whether original features are passed to the final stacking estimator.</summary>
            [JsonPropertyName("passthrough")]
            public required bool Passthrough
            {
                get; init;
            }
        }

        /// <summary>Contains the estimator configuration for StackingRegressor.</summary>
        public sealed class StackingRegressorClassifierParamsEstimatorModel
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
            public required StackingRegressorClassifierParamsEstimatorParamsModel EstimatorParams
            {
                get; init;
            }
        }

        /// <summary>Contains parameters for an estimator used by StackingRegressor.</summary>
        public sealed class StackingRegressorClassifierParamsEstimatorParamsModel
        {
            /// <summary>Gets the maximum depth of an estimator tree.</summary>
            [JsonPropertyName("max_depth")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public int? MaxDepth
            {
                get; init;
            }

            /// <summary>Gets the regularization parameter for the selected estimator.</summary>
            [JsonPropertyName("alpha")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public double? Alpha
            {
                get; init;
            }
        }

    }
}
