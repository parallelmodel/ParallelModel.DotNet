using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.GaussianProcess.Models.Requests
{
    public sealed class GaussianProcessClassifierJobSendRequestModel : IParallelModelGaussianProcessSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required GaussianProcessClassifierInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelGaussianProcessOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class GaussianProcessClassifierInputModel : IValidatableObject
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
            public required GaussianProcessClassifierParamsModel ClassifierParams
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

                if (!string.Equals(ClassifierType, "GaussianProcessClassifier", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only GaussianProcessClassifier is supported.",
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

        public sealed class GaussianProcessClassifierParamsModel
        {
            [JsonPropertyName("kernel")]
            [Required]
            public required GaussianProcessClassifierKernelModel Kernel
            {
                get; init;
            }

            [JsonPropertyName("max_iter_predict")]
            public required int MaxIterPredict
            {
                get; init;
            }

            [JsonPropertyName("random_state")]
            public required int RandomState
            {
                get; init;
            }
        }

        public sealed class GaussianProcessClassifierKernelModel
        {
            [JsonPropertyName("name")]
            [Required]
            public required string Name
            {
                get; init;
            }

            [JsonPropertyName("params")]
            [Required]
            public required GaussianProcessClassifierKernelParamsModel Params
            {
                get; init;
            }
        }

        public sealed class GaussianProcessClassifierKernelParamsModel
        {
            [JsonPropertyName("length_scale")]
            public required double LengthScale
            {
                get; init;
            }
        }
    }
}
