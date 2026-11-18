using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Preprocessing.Models.Requests
{

    public sealed class FunctionTransformerJobSendRequestModel
        : IParallelModelPreprocessingSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required FunctionTransformerInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelPreprocessingOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class FunctionTransformerInputModel
            : IValidatableObject
        {
            [JsonPropertyName("input_blob_id")]
            [Required]
            public required Guid InputBlobId
            {
                get; init;
            }

            [JsonPropertyName("preprocessor_type")]
            [Required]
            public required string PreprocessorType
            {
                get; init;
            }

            [JsonPropertyName("preprocessor_params")]
            [Required]
            public required FunctionTransformerParams PreprocessorParams
            {
                get; init;
            }

            [JsonPropertyName("feature_columns")]
            [Required]
            [MinLength(1)]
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
            public string? TargetColumn
            {
                get; init;
            }

            [JsonPropertyName("keep_other_columns")]
            public required bool KeepOtherColumns
            {
                get; init;
            }

            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
            {
                get; init;
            }

            public IEnumerable<ValidationResult> Validate(
                ValidationContext validationContext)
            {
                if (InputBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "input_blob_id must be a valid, non-empty GUID.",
                        [nameof(InputBlobId)]);
                }

                if (!string.Equals(
                    PreprocessorType,
                    "FunctionTransformer",
                    StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only FunctionTransformer is supported.",
                        [nameof(PreprocessorType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }

                if (FeatureColumns is not null &&
                    FeatureColumns.Any(string.IsNullOrWhiteSpace))
                {
                    yield return new ValidationResult(
                        "feature_columns must contain valid column names.",
                        [nameof(FeatureColumns)]);
                }
            }
        }

        public sealed class FunctionTransformerParams
            : IValidatableObject
        {
            [JsonPropertyName("func")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string? Func
            {
                get; init;
            }

            [JsonPropertyName("inverse_func")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string? InverseFunc
            {
                get; init;
            }

            public IEnumerable<ValidationResult> Validate(
                ValidationContext validationContext)
            {
                if (Func is not null &&
                    string.IsNullOrWhiteSpace(Func))
                {
                    yield return new ValidationResult(
                        "func must not be empty or whitespace.",
                        [nameof(Func)]);
                }

                if (InverseFunc is not null &&
                    string.IsNullOrWhiteSpace(InverseFunc))
                {
                    yield return new ValidationResult(
                        "inverse_func must not be empty or whitespace.",
                        [nameof(InverseFunc)]);
                }
            }
        }
    }
}
