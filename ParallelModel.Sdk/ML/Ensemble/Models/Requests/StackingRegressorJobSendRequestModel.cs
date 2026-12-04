using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Ensemble.Models.Requests
{
    public sealed class StackingRegressorJobSendRequestModel : IParallelModelEnsembleSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required StackingRegressorInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelEnsembleOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 1800;

        public sealed class StackingRegressorInputModel : IValidatableObject
        {
            [JsonPropertyName("train_blob_id")]
            public required Guid TrainBlobId
            {
                get; init;
            }

            [JsonPropertyName("test_blob_id")]
            public required Guid TestBlobId
            {
                get; init;
            }

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            [JsonPropertyName("data_type")]
            [Required]
            public required string DataType
            {
                get; init;
            }

            [JsonPropertyName("feature_columns")]
            [Required]
            [MinLength(1)]
            public required List<string> FeatureColumns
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
            public required StackingRegressorClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
            {
                get; init;
            }

            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn
            {
                get; init;
            }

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

        public sealed class StackingRegressorClassifierParamsModel
        {
            [JsonPropertyName("estimators")]
            public required List<StackingRegressorClassifierParamsEstimatorModel> Estimators
            {
                get; init;
            }

            [JsonPropertyName("final_estimator")]
            public required StackingRegressorClassifierParamsEstimatorModel FinalEstimator
            {
                get; init;
            }

            [JsonPropertyName("cv")]
            public required int Cv
            {
                get; init;
            }

            [JsonPropertyName("passthrough")]
            public required bool Passthrough
            {
                get; init;
            }
        }

        public sealed class StackingRegressorClassifierParamsEstimatorModel
        {
            [JsonPropertyName("name")]
            public required string Name
            {
                get; init;
            }

            [JsonPropertyName("estimator_type")]
            public required string EstimatorType
            {
                get; init;
            }

            [JsonPropertyName("estimator_params")]
            public required StackingRegressorClassifierParamsEstimatorParamsModel EstimatorParams
            {
                get; init;
            }
        }

        public sealed class StackingRegressorClassifierParamsEstimatorParamsModel
        {
            [JsonPropertyName("max_depth")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public int? MaxDepth
            {
                get; init;
            }

            [JsonPropertyName("alpha")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public double? Alpha
            {
                get; init;
            }
        }

    }
}
