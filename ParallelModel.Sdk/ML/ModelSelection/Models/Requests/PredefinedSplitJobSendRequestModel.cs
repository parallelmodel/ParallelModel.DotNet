using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.ModelSelection.Models.Requests
{

    public sealed class PredefinedSplitJobSendRequestModel : IParallelModelModelSelectionSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required PredefinedSplitInputModel Input { get; init; }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelModelSelectionOutputModel Output { get; init; }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;





        public sealed class PredefinedSplitInputModel : IValidatableObject
        {

            [JsonPropertyName("input_blob_id")]
            public required Guid InputBlobId { get; init; }

            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns { get; init; }

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat { get; init; }

            [JsonPropertyName("algorithm_type")]
            [Required]
            public required string AlgorithmType { get; init; }

            [JsonPropertyName("algorithm_params")]
            [Required]
            public required PredefinedSplitAlgorithmParamsModel AlgorithmParams { get; init; }

            [JsonPropertyName("fold_column")]
            public required string FoldColumn { get; init; }

            [JsonPropertyName("evaluation")]
            public object? Evaluation { get; init; }

            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs { get; init; }

            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn { get; init; }

            public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
            {
                if (InputBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "input_blob_id must be a valid, non-empty GUID.",
                        [nameof(InputBlobId)]);
                }

                if (!string.Equals(AlgorithmType, "PredefinedSplit", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only PredefinedSplit is supported.",
                        [nameof(AlgorithmType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }
            }
        }

        public sealed class PredefinedSplitAlgorithmParamsModel
        {
        }
    }
}
