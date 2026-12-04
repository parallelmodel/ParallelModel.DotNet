using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Preprocessing.Models.Requests
{

    /// <summary>Represents the submission request for a FunctionTransformer job.</summary>
    public sealed class FunctionTransformerJobSendRequestModel
        : IParallelModelPreprocessingSendRequest
    {
        /// <summary>Gets or sets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required FunctionTransformerInputModel Input
        {
            get; init;
        }

        /// <summary>Gets or sets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelPreprocessingOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets or sets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for FunctionTransformer.</summary>
        public sealed class FunctionTransformerInputModel
            : IValidatableObject
        {
            /// <summary>Gets or sets the identifier of the blob containing the input data.</summary>
            [JsonPropertyName("input_blob_id")]
            [Required]
            public required Guid InputBlobId
            {
                get; init;
            }

            /// <summary>Gets or sets the identifier of the preprocessing operation.</summary>
            [JsonPropertyName("preprocessor_type")]
            [Required]
            public required string PreprocessorType
            {
                get; init;
            }

            /// <summary>Gets or sets the parameters for the selected preprocessing operation.</summary>
            [JsonPropertyName("preprocessor_params")]
            [Required]
            public required FunctionTransformerParams PreprocessorParams
            {
                get; init;
            }

            /// <summary>Gets or sets the names of columns used as input features.</summary>
            [JsonPropertyName("feature_columns")]
            [Required]
            [MinLength(1)]
            public required List<string> FeatureColumns
            {
                get; init;
            }

            /// <summary>Gets or sets the format of the input or reported dataset file.</summary>
            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            /// <summary>Gets or sets the name of the target column used for supervised learning.</summary>
            [JsonPropertyName("target_column")]
            public string? TargetColumn
            {
                get; init;
            }

            /// <summary>Gets or sets whether columns not selected for transformation are retained.</summary>
            [JsonPropertyName("keep_other_columns")]
            public required bool KeepOtherColumns
            {
                get; init;
            }

            /// <summary>Gets or sets whether graph or plot generation is requested.</summary>
            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
            {
                get; init;
            }

            /// <summary>Checks the input configuration for validation errors.</summary>
            /// <param name="validationContext">The context in which validation is performed.</param>
            /// <returns>The validation errors identified in the input configuration.</returns>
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

        /// <summary>Contains the preprocessing parameters for FunctionTransformer.</summary>
        public sealed class FunctionTransformerParams
            : IValidatableObject
        {
            /// <summary>Gets or sets the identifier of the forward transformation function.</summary>
            [JsonPropertyName("func")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string? Func
            {
                get; init;
            }

            /// <summary>Gets or sets the identifier of the inverse transformation function.</summary>
            [JsonPropertyName("inverse_func")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string? InverseFunc
            {
                get; init;
            }

            /// <summary>Checks the input configuration for validation errors.</summary>
            /// <param name="validationContext">The context in which validation is performed.</param>
            /// <returns>The validation errors identified in the input configuration.</returns>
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
