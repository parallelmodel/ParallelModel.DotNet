using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.ModelSelection.Models.Requests
{

    /// <summary>Represents the submission request for a HalvingGridSearchCV job.</summary>
    public sealed class HalvingGridSearchCVJobSendRequestModel : IParallelModelModelSelectionSendRequest
    {
        /// <summary>Gets or sets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required HalvingGridSearchCVInputModel Input { get; init; }

        /// <summary>Gets or sets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelModelSelectionOutputModel Output { get; init; }

        /// <summary>Gets or sets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;





        /// <summary>Contains the input data and algorithm configuration for HalvingGridSearchCV.</summary>
        public sealed class HalvingGridSearchCVInputModel : IValidatableObject
        {

            /// <summary>Gets or sets the identifier of the blob containing the input data.</summary>
            [JsonPropertyName("input_blob_id")]
            public required Guid InputBlobId { get; init; }

            /// <summary>Gets or sets the names of columns used as input features.</summary>
            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns { get; init; }

            /// <summary>Gets or sets the format of the input or reported dataset file.</summary>
            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat { get; init; }

            /// <summary>Gets or sets the identifier of the model selection algorithm.</summary>
            [JsonPropertyName("algorithm_type")]
            [Required]
            public required string AlgorithmType { get; init; }

            /// <summary>Gets or sets the parameters supplied to the selected dataset algorithm.</summary>
            [JsonPropertyName("algorithm_params")]
            [Required]
            public required HalvingGridSearchCVAlgorithmParamsModel AlgorithmParams { get; init; }

            /// <summary>Gets or sets the evaluation configuration or data associated with the job.</summary>
            [JsonPropertyName("evaluation")]
            public object? Evaluation { get; init; }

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

                if (!string.Equals(AlgorithmType, "HalvingGridSearchCV", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only HalvingGridSearchCV is supported.",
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

        /// <summary>Contains the algorithm parameters for HalvingGridSearchCV.</summary>
        public sealed class HalvingGridSearchCVAlgorithmParamsModel
        {

            /// <summary>Gets or sets the configuration of the base estimator.</summary>
            [JsonPropertyName("estimator")]
            public required HalvingGridSearchCVAlgorithmParamsEstimatorModel Estimator { get; init; }

            /// <summary>Gets or sets the cross-validation configuration expressed as an integer.</summary>
            [JsonPropertyName("cv")]
            public required int Cv { get; init; }

            /// <summary>Gets or sets the number of parallel jobs requested for execution.</summary>
            [JsonPropertyName("n_jobs")]
            public required int NJobs { get; init; }

            /// <summary>Gets or sets the grid of candidate hyperparameter values.</summary>
            [JsonPropertyName("param_grid")]
            public required HalvingGridSearchCVAlgorithmParamsParamGridModel ParamGrid { get; init; }
        }

        /// <summary>Contains the base estimator configuration for HalvingGridSearchCV.</summary>
        public sealed class HalvingGridSearchCVAlgorithmParamsEstimatorModel
        {

            /// <summary>Gets or sets the identifier of the configured estimator type.</summary>
            [JsonPropertyName("type")]
            public required string Type { get; init; }

            /// <summary>Gets or sets the parameters for the configured estimator.</summary>
            [JsonPropertyName("params")]
            public required HalvingGridSearchCVAlgorithmParamsEstimatorModelParamsModel Params { get; init; }
        }

        /// <summary>Contains the hyperparameter search grid for HalvingGridSearchCV.</summary>
        public sealed class HalvingGridSearchCVAlgorithmParamsParamGridModel
        {

            /// <summary>Gets or sets the inverse regularization strength for the estimator.</summary>
            [JsonPropertyName("C")]
            public required List<double> C { get; init; }
        }

        /// <summary>Contains the base estimator parameters for HalvingGridSearchCV.</summary>
        public sealed class HalvingGridSearchCVAlgorithmParamsEstimatorModelParamsModel
        {

            /// <summary>Gets or sets the maximum number of iterations.</summary>
            [JsonPropertyName("max_iter")]
            public required int MaxIter { get; init; }
        }
    }
}
