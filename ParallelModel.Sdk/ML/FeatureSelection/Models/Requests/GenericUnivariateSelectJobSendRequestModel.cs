using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureSelection.Models.Requests
{

    /// <summary>Represents the submission request for a GenericUnivariateSelect job.</summary>
    public sealed class GenericUnivariateSelectJobSendRequestModel : IParallelModelFeatureSelectionSendRequest
    {
        /// <summary>Gets or sets the input data and algorithm configuration for the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required GenericUnivariateSelectInputModel Input { get; init; }

        /// <summary>Gets or sets the requested output artifact metadata.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelFeatureSelectionOutputModel Output { get; init; }

        /// <summary>Gets or sets the requested job timeout in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for GenericUnivariateSelect.</summary>
        public sealed class GenericUnivariateSelectInputModel : IValidatableObject
        {
            /// <summary>Gets or sets the identifier of the blob containing the input data.</summary>
            [JsonPropertyName("input_blob_id")]
            public required Guid InputBlobId { get; init; }

            /// <summary>Gets or sets the format of the input or reported dataset file.</summary>
            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat { get; init; }

            /// <summary>Gets or sets the data type designation supplied to the job.</summary>
            [JsonPropertyName("data_type")]
            [Required]
            public required string DataType { get; init; }

            /// <summary>Gets or sets the names of columns used as input features.</summary>
            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns { get; init; }

            /// <summary>Gets or sets the identifier of the selected feature selection algorithm.</summary>
            [JsonPropertyName("algorithm_type")]
            [Required]
            public required string AlgorithmType { get; init; }

            /// <summary>Gets or sets the parameters for the selected feature selection algorithm.</summary>
            [JsonPropertyName("algorithm_params")]
            [Required]
            public required GenericUnivariateSelectAlgorithmParamsModel AlgorithmParams { get; init; }

            /// <summary>Gets or sets the evaluation configuration or data associated with the job.</summary>
            [JsonPropertyName("evaluation")]
            [Required]
            public required GenericUnivariateSelectEvaluationModel Evaluation { get; init; }

            /// <summary>Gets or sets whether graph or plot generation is requested.</summary>
            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs { get; init; }

            /// <summary>Gets or sets the name of the target column used for supervised learning.</summary>
            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn { get; init; }

            /// <summary>Checks the input configuration for validation errors.</summary>
            /// <param name="validationContext">The context in which validation is performed.</param>
            /// <returns>The validation errors identified in the input configuration.</returns>
            public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
            {
                if (InputBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "input_blob_id must be a valid, non-empty GUID.",
                        [nameof(InputBlobId)]);
                }

                if (!string.Equals(AlgorithmType, "GenericUnivariateSelect", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only GenericUnivariateSelect is supported.",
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

        /// <summary>Contains the feature selection algorithm parameters for GenericUnivariateSelect.</summary>
        public sealed class GenericUnivariateSelectAlgorithmParamsModel
        {
            /// <summary>Gets or sets the identifier of the feature scoring function.</summary>
            [JsonPropertyName("score_func")]
            [Required]
            public required string ScoreFunc { get; init; }

            /// <summary>Gets or sets the feature selection mode for the univariate selector.</summary>
            [JsonPropertyName("mode")]
            [Required]
            public required string Mode { get; init; }

            /// <summary>Gets or sets the parameter value for the configured univariate selection mode.</summary>
            [JsonPropertyName("param")]
            public required int Param { get; init; }
        }

        /// <summary>Contains evaluation settings for GenericUnivariateSelect.</summary>
        public sealed class GenericUnivariateSelectEvaluationModel
        {
            /// <summary>Gets or sets the size or proportion of the test partition as specified by the value.</summary>
            [JsonPropertyName("test_size")]
            public required double TestSize { get; init; }

            /// <summary>Gets or sets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            public required int RandomState { get; init; }

            /// <summary>Gets or sets whether data is shuffled.</summary>
            [JsonPropertyName("shuffle")]
            public required bool Shuffle { get; init; }

            /// <summary>Gets or sets whether stratification is requested for the evaluation split.</summary>
            [JsonPropertyName("stratify")]
            public required bool Stratify { get; init; }
        }
    }
}
