using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Preprocessing.Models.Requests
{

    /// <summary>Represents the submission request for a QuantileTransformer job.</summary>
    public sealed class QuantileTransformerJobSendRequestModel
        : IParallelModelPreprocessingSendRequest
    {
        /// <summary>Gets or sets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required QuantileTransformerInputModel Input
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

        /// <summary>Contains the input data and algorithm configuration for QuantileTransformer.</summary>
        public sealed class QuantileTransformerInputModel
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
            public required QuantileTransformerParams PreprocessorParams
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
                    "QuantileTransformer",
                    StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only QuantileTransformer is supported.",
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

        /// <summary>Contains the preprocessing parameters for QuantileTransformer.</summary>
        public sealed class QuantileTransformerParams
        {
            /// <summary>Gets or sets the number of quantiles used by the transformation.</summary>
            [JsonPropertyName("n_quantiles")]
            [Required]
            [Range(1, int.MaxValue)]
            public required int NQuantiles
            {
                get; init;
            }

            /// <summary>Gets or sets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            [Range(0, int.MaxValue)]
            public int? RandomState
            {
                get; init;
            }
        }
    }
}
