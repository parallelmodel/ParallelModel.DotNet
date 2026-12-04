using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureExtraction.Models.Requests
{
    public sealed class HashingVectorizerJobSendRequestModel : IParallelModelFeatureExtractionSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required HashingVectorizerInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelFeatureExtractionOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class HashingVectorizerInputModel : IValidatableObject
        {
            [JsonPropertyName("input_blob_id")]
            [Required]
            public required Guid InputBlobId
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
            public required HashingVectorizerClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            [JsonPropertyName("text_column")]
            [Required]
            public required string TextColumn
            {
                get; init;
            }

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            [JsonPropertyName("evaluation")]
            [Required]
            public required HashingVectorizerEvaluationModel Evaluation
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
                if (InputBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "input_blob_id must be a valid, non-empty GUID.",
                        [nameof(InputBlobId)]);
                }

                if (!string.Equals(ClassifierType, "HashingVectorizer", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only HashingVectorizer is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }

                if (string.IsNullOrWhiteSpace(TextColumn))
                {
                    yield return new ValidationResult(
                        "text_column must not be empty.",
                        [nameof(TextColumn)]);
                }
            }
        }

        public sealed class HashingVectorizerClassifierParamsModel
        {
            [JsonPropertyName("n_features")]
            public required int NFeatures
            {
                get; init;
            }

            [JsonPropertyName("alternate_sign")]
            public required bool AlternateSign
            {
                get; init;
            }

            [JsonPropertyName("norm")]
            [Required]
            public required string Norm
            {
                get; init;
            }
        }

        public sealed class HashingVectorizerEvaluationModel
        {
            [JsonPropertyName("test_size")]
            public required double TestSize
            {
                get; init;
            }

            [JsonPropertyName("random_state")]
            public required int RandomState
            {
                get; init;
            }

            [JsonPropertyName("shuffle")]
            public required bool Shuffle
            {
                get; init;
            }
        }

    }
}
