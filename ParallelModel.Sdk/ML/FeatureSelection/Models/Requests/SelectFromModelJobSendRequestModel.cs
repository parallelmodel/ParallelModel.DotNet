using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureSelection.Models.Requests
{

    public sealed class SelectFromModelJobSendRequestModel : IParallelModelFeatureSelectionSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required SelectFromModelInputModel Input { get; init; }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelFeatureSelectionOutputModel Output { get; init; }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class SelectFromModelInputModel : IValidatableObject
        {
            [JsonPropertyName("input_blob_id")]
            public required Guid InputBlobId { get; init; }

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat { get; init; }

            [JsonPropertyName("data_type")]
            [Required]
            public required string DataType { get; init; }

            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns { get; init; }

            [JsonPropertyName("algorithm_type")]
            [Required]
            public required string AlgorithmType { get; init; }

            [JsonPropertyName("algorithm_params")]
            [Required]
            public required SelectFromModelAlgorithmParamsModel AlgorithmParams { get; init; }

            [JsonPropertyName("evaluation")]
            [Required]
            public required SelectFromModelEvaluationModel Evaluation { get; init; }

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

                if (!string.Equals(AlgorithmType, "SelectFromModel", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only SelectFromModel is supported.",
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

        public sealed class SelectFromModelAlgorithmParamsModel
        {
            [JsonPropertyName("estimator")]
            [Required]
            public required SelectFromModelEstimatorModel Estimator { get; init; }

            [JsonPropertyName("threshold")]
            [Required]
            public required string Threshold { get; init; }
        }

        public sealed class SelectFromModelEstimatorModel
        {
            [JsonPropertyName("type")]
            [Required]
            public required string Type { get; init; }

            [JsonPropertyName("params")]
            [Required]
            public required SelectFromModelEstimatorParamsModel Params { get; init; }
        }

        public sealed class SelectFromModelEstimatorParamsModel
        {
            [JsonPropertyName("n_estimators")]
            public required int NEstimators { get; init; }

            [JsonPropertyName("random_state")]
            public required int RandomState { get; init; }
        }

        public sealed class SelectFromModelEvaluationModel
        {
            [JsonPropertyName("test_size")]
            public required double TestSize { get; init; }

            [JsonPropertyName("random_state")]
            public required int RandomState { get; init; }

            [JsonPropertyName("shuffle")]
            public required bool Shuffle { get; init; }

            [JsonPropertyName("stratify")]
            public required bool Stratify { get; init; }
        }
    }
}
