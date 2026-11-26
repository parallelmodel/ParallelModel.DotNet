using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Impute.Models.Requests
{
    public sealed class IterativeImputerJobSendRequestModel : IParallelModelImputeSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required IterativeImputerInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelImputeOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class IterativeImputerInputModel : IValidatableObject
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
            public required IterativeImputerClassifierParamsModel ClassifierParams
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

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            [JsonPropertyName("missing_tokens")]
            [Required]
            public required List<string> MissingTokens
            {
                get; init;
            }

            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn
            {
                get; init;
            }

            [JsonPropertyName("keep_other_columns")]
            [Required]
            public required bool KeepOtherColumns { get; init; } = true;


            [JsonPropertyName("evaluation")]
            [Required]
            public required IterativeImputerEvaluationModel Evaluation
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

                if (!string.Equals(ClassifierType, "IterativeImputer", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only IterativeImputer is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }

                if (string.IsNullOrWhiteSpace(DataType))
                {
                    yield return new ValidationResult(
                        "data_type must not be empty.",
                        [nameof(DataType)]);
                }
            }
        }

        public sealed class IterativeImputerClassifierParamsModel
        {
            [JsonPropertyName("max_iter")]
            public required int MaxIter
            {
                get; init;
            }

            [JsonPropertyName("initial_strategy")]
            [Required]
            public required string InitialStrategy
            {
                get; init;
            }

            [JsonPropertyName("random_state")]
            public required int RandomState
            {
                get; init;
            }

            [JsonPropertyName("add_indicator")]
            public required bool AddIndicator
            {
                get; init;
            }
        }

        public sealed class IterativeImputerEvaluationModel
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