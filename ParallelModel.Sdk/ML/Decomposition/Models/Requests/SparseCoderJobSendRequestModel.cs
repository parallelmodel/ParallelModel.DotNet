using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Decomposition.Models.Requests
{
    public sealed class SparseCoderJobSendRequestModel : IParallelModelDecompositionSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required SparseCoderInputModel Input { get; init; }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelDecompositionOutputModel Output { get; init; }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class SparseCoderInputModel : IValidatableObject
        {
            [JsonPropertyName("input_blob_id")]
            [Required]
            public required Guid InputBlobId { get; init; }

            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType { get; init; }

            [JsonPropertyName("classifier_params")]
            [Required]
            public required SparseCoderClassifierParamsModel ClassifierParams { get; init; }

            [JsonPropertyName("text_column")]
            [Required]
            public required string TextColumn { get; init; }

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat { get; init; }

            [JsonPropertyName("vectorizer_params")]
            [Required]
            public required SparseCoderVectorizerParamsModel VectorizerParams { get; init; }

            [JsonPropertyName("evaluation")]
            [Required]
            public required SparseCoderEvaluationModel Evaluation { get; init; }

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

                if (!string.Equals(ClassifierType, "SparseCoder", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only SparseCoder is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(TextColumn))
                {
                    yield return new ValidationResult(
                        "text_column must not be empty.",
                        [nameof(TextColumn)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }
            }
        }

        public sealed class SparseCoderClassifierParamsModel
        {
            [JsonPropertyName("n_components")]
            public required int NComponents { get; init; }

            [JsonPropertyName("transform_algorithm")]
            public required string TransformAlgorithm { get; init; }

            [JsonPropertyName("transform_alpha")]
            public required double TransformAlpha { get; init; }
        }

        public sealed class SparseCoderVectorizerParamsModel
        {
            [JsonPropertyName("ngram_range")]
            public required List<int> NgramRange { get; init; }

            [JsonPropertyName("max_features")]
            public required int MaxFeatures { get; init; }

            [JsonPropertyName("min_df")]
            public required int MinDf { get; init; }
        }

        public sealed class SparseCoderEvaluationModel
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
