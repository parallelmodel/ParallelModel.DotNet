using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureSelection.Models.Requests
{

    /// <summary>Represents the submission request for a SelectFromModel job.</summary>
    public sealed class SelectFromModelJobSendRequestModel : IParallelModelFeatureSelectionSendRequest
    {
        /// <summary>Gets or sets the input data and algorithm configuration for the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required SelectFromModelInputModel Input { get; init; }

        /// <summary>Gets or sets the requested output artifact metadata.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelFeatureSelectionOutputModel Output { get; init; }

        /// <summary>Gets or sets the requested job timeout in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for SelectFromModel.</summary>
        public sealed class SelectFromModelInputModel : IValidatableObject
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
            public required SelectFromModelAlgorithmParamsModel AlgorithmParams { get; init; }

            /// <summary>Gets or sets the evaluation configuration or data associated with the job.</summary>
            [JsonPropertyName("evaluation")]
            [Required]
            public required SelectFromModelEvaluationModel Evaluation { get; init; }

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

        /// <summary>Contains the feature selection algorithm parameters for SelectFromModel.</summary>
        public sealed class SelectFromModelAlgorithmParamsModel
        {
            /// <summary>Gets or sets the configuration of the base estimator.</summary>
            [JsonPropertyName("estimator")]
            [Required]
            public required SelectFromModelEstimatorModel Estimator { get; init; }

            /// <summary>Gets or sets the threshold used to decide which features are retained.</summary>
            [JsonPropertyName("threshold")]
            [Required]
            public required string Threshold { get; init; }
        }

        /// <summary>Contains the base estimator configuration for SelectFromModel.</summary>
        public sealed class SelectFromModelEstimatorModel
        {
            /// <summary>Gets or sets the identifier of the configured estimator or kernel type.</summary>
            [JsonPropertyName("type")]
            [Required]
            public required string Type { get; init; }

            /// <summary>Gets or sets the parameters associated with the configured estimator or kernel.</summary>
            [JsonPropertyName("params")]
            [Required]
            public required SelectFromModelEstimatorParamsModel Params { get; init; }
        }

        /// <summary>Contains the base estimator parameters for SelectFromModel.</summary>
        public sealed class SelectFromModelEstimatorParamsModel
        {
            /// <summary>Gets or sets the number of estimators to construct.</summary>
            [JsonPropertyName("n_estimators")]
            public required int NEstimators { get; init; }

            /// <summary>Gets or sets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            public required int RandomState { get; init; }
        }

        /// <summary>Contains evaluation settings for SelectFromModel.</summary>
        public sealed class SelectFromModelEvaluationModel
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
