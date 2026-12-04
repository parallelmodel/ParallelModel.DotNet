using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Neighbors.Models.Requests
{
    public sealed class RadiusNeighborsClassifierJobSendRequestModel : IParallelModelNeighborsSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required RadiusNeighborsClassifierInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelNeighborsOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class RadiusNeighborsClassifierInputModel : IValidatableObject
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

            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType
            {
                get; init;
            }

            [JsonPropertyName("classifier_params")]
            [Required]
            public required RadiusNeighborsClassifierParamsModel ClassifierParams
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
            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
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

                if (!string.Equals(ClassifierType, "RadiusNeighborsClassifier", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only RadiusNeighborsClassifier is supported.",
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

        public sealed class RadiusNeighborsClassifierParamsModel
        {
            [JsonPropertyName("radius")]
            public required double Radius
            {
                get; init;
            }

            [JsonPropertyName("outlier_label")]
            [Required]
            public required string OutlierLabel
            {
                get; init;
            }
        }

    }
}
