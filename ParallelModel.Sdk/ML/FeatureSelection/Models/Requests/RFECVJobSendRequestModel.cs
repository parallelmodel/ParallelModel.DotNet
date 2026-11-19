using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureSelection.Models.Requests
{

    public sealed class RFECVJobSendRequestModel : IParallelModelFeatureSelectionSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required RFECVInputModel Input { get; init; }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelFeatureSelectionOutputModel Output { get; init; }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class RFECVInputModel : IValidatableObject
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
            public required RFECVAlgorithmParamsModel AlgorithmParams { get; init; }

            [JsonPropertyName("evaluation")]
            [Required]
            public required RFECVEvaluationModel Evaluation { get; init; }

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

                if (!string.Equals(AlgorithmType, "RFECV", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only RFECV is supported.",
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

        public sealed class RFECVAlgorithmParamsModel
        {
            [JsonPropertyName("estimator")]
            [Required]
            public required RFECVEstimatorModel Estimator { get; init; }

            [JsonPropertyName("cv")]
            public required int Cv { get; init; }

            [JsonPropertyName("scoring")]
            [Required]
            public required string Scoring { get; init; }

            [JsonPropertyName("step")]
            public required int Step { get; init; }

            [JsonPropertyName("min_features_to_select")]
            public required int MinFeaturesToSelect { get; init; }
        }

        public sealed class RFECVEstimatorModel
        {
            [JsonPropertyName("type")]
            [Required]
            public required string Type { get; init; }

            [JsonPropertyName("params")]
            [Required]
            public required RFECVEstimatorParamsModel Params { get; init; }
        }

        public sealed class RFECVEstimatorParamsModel
        {
            [JsonPropertyName("max_iter")]
            public required int MaxIter { get; init; }

            [JsonPropertyName("random_state")]
            public required int RandomState { get; init; }
        }

        public sealed class RFECVEvaluationModel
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
