using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.ModelSelection.Models.Requests
{

    /// <summary>Represents the submission request for a TunedThresholdClassifierCV job.</summary>
    public sealed class TunedThresholdClassifierCVJobSendRequestModel : IParallelModelModelSelectionSendRequest
    {
        /// <summary>Gets or sets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required TunedThresholdClassifierCVInputModel Input { get; init; }

        /// <summary>Gets or sets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelModelSelectionOutputModel Output { get; init; }

        /// <summary>Gets or sets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;





        /// <summary>Contains the input data and algorithm configuration for TunedThresholdClassifierCV.</summary>
        public sealed class TunedThresholdClassifierCVInputModel : IValidatableObject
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
            public required TunedThresholdClassifierCVAlgorithmParamsModel AlgorithmParams { get; init; }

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

                if (!string.Equals(AlgorithmType, "TunedThresholdClassifierCV", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only TunedThresholdClassifierCV is supported.",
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

        /// <summary>Contains the algorithm parameters for TunedThresholdClassifierCV.</summary>
        public sealed class TunedThresholdClassifierCVAlgorithmParamsModel
        {

            /// <summary>Gets or sets the configuration of the base estimator.</summary>
            [JsonPropertyName("estimator")]
            public required TunedThresholdClassifierCVAlgorithmParamsEstimatorModel Estimator { get; init; }

            /// <summary>Gets or sets the cross-validation configuration expressed as an integer.</summary>
            [JsonPropertyName("cv")]
            public required int Cv { get; init; }

            /// <summary>Gets or sets the number of parallel jobs requested for execution.</summary>
            [JsonPropertyName("n_jobs")]
            public required int NJobs { get; init; }

            /// <summary>Gets or sets the threshold values reported by the job.</summary>
            [JsonPropertyName("thresholds")]
            public required int Thresholds { get; init; }

            /// <summary>Gets or sets whether cross-validation results are retained.</summary>
            [JsonPropertyName("store_cv_results")]
            public required bool StoreCvResults { get; init; }

            /// <summary>Gets or sets the estimator response method used for scoring or thresholding.</summary>
            [JsonPropertyName("response_method")]
            public required string ResponseMethod { get; init; }
        }

        /// <summary>Contains the base estimator configuration for TunedThresholdClassifierCV.</summary>
        public sealed class TunedThresholdClassifierCVAlgorithmParamsEstimatorModel
        {

            /// <summary>Gets or sets the identifier of the configured estimator type.</summary>
            [JsonPropertyName("type")]
            public required string Type { get; init; }

            /// <summary>Gets or sets the parameters for the configured estimator.</summary>
            [JsonPropertyName("params")]
            public required TunedThresholdClassifierCVAlgorithmParamsEstimatorModelParamsModel Params { get; init; }
        }

        /// <summary>Contains the base estimator parameters for TunedThresholdClassifierCV.</summary>
        public sealed class TunedThresholdClassifierCVAlgorithmParamsEstimatorModelParamsModel
        {

            /// <summary>Gets or sets the maximum number of iterations.</summary>
            [JsonPropertyName("max_iter")]
            public required int MaxIter { get; init; }
        }
    }
}
