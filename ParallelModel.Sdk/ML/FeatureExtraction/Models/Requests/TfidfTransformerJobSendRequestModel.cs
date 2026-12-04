using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureExtraction.Models.Requests
{
    public sealed class TfidfTransformerJobSendRequestModel : IParallelModelFeatureExtractionSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required TfidfTransformerInputModel Input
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

        public sealed class TfidfTransformerInputModel : IValidatableObject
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
            public required TfidfTransformerClassifierParamsModel ClassifierParams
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
            public required TfidfTransformerEvaluationModel Evaluation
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

                if (!string.Equals(ClassifierType, "TfidfTransformer", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only TfidfTransformer is supported.",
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

        public sealed class TfidfTransformerClassifierParamsModel
        {
            [JsonPropertyName("norm")]
            [Required]
            public required string Norm
            {
                get; init;
            }

            [JsonPropertyName("use_idf")]
            public required bool UseIdf
            {
                get; init;
            }

            [JsonPropertyName("count_params")]
            [Required]
            public required TfidfTransformerClassifierParamsCountParamsModel CountParams
            {
                get; init;
            }
        }

        public sealed class TfidfTransformerClassifierParamsCountParamsModel
        {
            [JsonPropertyName("ngram_range")]
            [Required]
            public required List<int> NgramRange
            {
                get; init;
            }
        }

        public sealed class TfidfTransformerEvaluationModel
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
