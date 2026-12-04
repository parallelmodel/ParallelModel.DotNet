using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.RandomProjection.Models.Requests
{
    public sealed class GaussianRandomProjectionJobSendRequestModel : IParallelModelRandomProjectionSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required GaussianRandomProjectionInputModel Input { get; init; }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelRandomProjectionOutputModel Output { get; init; }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class GaussianRandomProjectionInputModel : IValidatableObject
        {
            [JsonPropertyName("input_blob_id")]
            [Required]
            public required Guid InputBlobId { get; init; }

            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType { get; init; }

            [JsonPropertyName("classifier_params")]
            [Required]
            public required GaussianRandomProjectionParamsModel ClassifierParams { get; init; }

            [JsonPropertyName("data_type")]
            [Required]
            public required string DataType { get; init; }

            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns { get; init; }

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat { get; init; }

            [JsonPropertyName("evaluation")]
            [Required]
            public required GaussianRandomProjectionEvaluationModel Evaluation { get; init; }

            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs { get; init; }

            public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
            {
                if (InputBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "input_blob_id must be a valid, non-empty GUID.",
                        [nameof(InputBlobId)]);
                }

                if (!string.Equals(ClassifierType, "GaussianRandomProjection", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only GaussianRandomProjection is supported.",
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

        public sealed class GaussianRandomProjectionParamsModel
        {
            [JsonPropertyName("n_components")]
            public required JsonElement NComponents { get; init; }

            [JsonPropertyName("eps")]
            public required double Eps { get; init; }

            [JsonPropertyName("compute_inverse_components")]
            public required bool ComputeInverseComponents { get; init; }

            [JsonPropertyName("random_state")]
            public required int RandomState { get; init; }
        }

        public sealed class GaussianRandomProjectionEvaluationModel
        {
            [JsonPropertyName("test_size")]
            public required double TestSize { get; init; }

            [JsonPropertyName("random_state")]
            public required int RandomState { get; init; }

            [JsonPropertyName("shuffle")]
            public required bool Shuffle { get; init; }
        }
    }
}
