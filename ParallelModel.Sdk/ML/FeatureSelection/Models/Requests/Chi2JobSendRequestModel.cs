using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureSelection.Models.Requests
{

    public sealed class Chi2JobSendRequestModel : IParallelModelFeatureSelectionSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required Chi2InputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelFeatureSelectionOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class Chi2InputModel : IValidatableObject
        {
            [JsonPropertyName("input_blob_id")]
            public required Guid InputBlobId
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
            public required List<string> FeatureColumns
            {
                get; init;
            }

            [JsonPropertyName("algorithm_type")]
            [Required]
            public required string AlgorithmType
            {
                get; init;
            }

            [JsonPropertyName("algorithm_params")]
            [Required]
            public required Chi2AlgorithmParamsModel AlgorithmParams
            {
                get; init;
            }

            [JsonPropertyName("evaluation")]
            [Required]
            public required Chi2EvaluationModel Evaluation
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
                if (InputBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "input_blob_id must be a valid, non-empty GUID.",
                        [nameof(InputBlobId)]);
                }

                if (!string.Equals(AlgorithmType, "chi2", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only chi2 is supported.",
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

        public sealed class Chi2AlgorithmParamsModel
        {
        }

        public sealed class Chi2EvaluationModel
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

            [JsonPropertyName("stratify")]
            public required bool Stratify
            {
                get; init;
            }
        }
    }
}
