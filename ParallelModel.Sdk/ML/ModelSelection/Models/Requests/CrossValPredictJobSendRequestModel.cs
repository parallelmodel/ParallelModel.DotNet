using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.ModelSelection.Models.Requests
{

    /// <summary>Represents the submission request for a CrossValPredict job.</summary>
    public sealed class CrossValPredictJobSendRequestModel : IParallelModelModelSelectionSendRequest
    {
        /// <summary>Gets or sets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required CrossValPredictInputModel Input
        {
            get; init;
        }

        /// <summary>Gets or sets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelModelSelectionOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets or sets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for CrossValPredict.</summary>
        public sealed class CrossValPredictInputModel : IValidatableObject
        {

            /// <summary>Gets or sets the identifier of the blob containing the input data.</summary>
            [JsonPropertyName("input_blob_id")]
            public required Guid InputBlobId
            {
                get; init;
            }

            /// <summary>Gets or sets the names of columns used as input features.</summary>
            [JsonPropertyName("feature_columns")]
            [Required]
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

            /// <summary>Gets or sets the identifier of the model selection algorithm.</summary>
            [JsonPropertyName("algorithm_type")]
            [Required]
            public required string AlgorithmType
            {
                get; init;
            }

            /// <summary>Gets or sets the parameters supplied to the selected dataset algorithm.</summary>
            [JsonPropertyName("algorithm_params")]
            [Required]
            public required CrossValPredictAlgorithmParamsModel AlgorithmParams
            {
                get; init;
            }

            /// <summary>Gets or sets the evaluation configuration or data associated with the job.</summary>
            [JsonPropertyName("evaluation")]
            public object? Evaluation
            {
                get; init;
            }

            /// <summary>Gets or sets whether graph or plot generation is requested.</summary>
            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
            {
                get; init;
            }

            /// <summary>Gets or sets the name of the target column used for supervised learning.</summary>
            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn
            {
                get; init;
            }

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

                if (!string.Equals(AlgorithmType, "cross_val_predict", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only cross_val_predict is supported.",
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

        /// <summary>Contains the algorithm parameters for CrossValPredict.</summary>
        public sealed class CrossValPredictAlgorithmParamsModel
        {

            /// <summary>Gets or sets the configuration of the base estimator.</summary>
            [JsonPropertyName("estimator")]
            public required CrossValPredictAlgorithmParamsEstimatorModel Estimator
            {
                get; init;
            }

            /// <summary>Gets or sets the cross-validation configuration expressed as an integer.</summary>
            [JsonPropertyName("cv")]
            public required int Cv
            {
                get; init;
            }

            /// <summary>Gets or sets the number of parallel jobs requested for execution.</summary>
            [JsonPropertyName("n_jobs")]
            public required int NJobs
            {
                get; init;
            }

            /// <summary>Gets or sets the estimator method used to generate predictions.</summary>
            [JsonPropertyName("method")]
            public required string Method
            {
                get; init;
            }
        }

        /// <summary>Contains the base estimator configuration for CrossValPredict.</summary>
        public sealed class CrossValPredictAlgorithmParamsEstimatorModel
        {

            /// <summary>Gets or sets the identifier of the configured estimator type.</summary>
            [JsonPropertyName("type")]
            public required string Type
            {
                get; init;
            }

            /// <summary>Gets or sets the parameters for the configured estimator.</summary>
            [JsonPropertyName("params")]
            public required CrossValPredictAlgorithmParamsEstimatorModelParamsModel Params
            {
                get; init;
            }
        }

        /// <summary>Contains the base estimator parameters for CrossValPredict.</summary>
        public sealed class CrossValPredictAlgorithmParamsEstimatorModelParamsModel
        {

            /// <summary>Gets or sets the maximum number of iterations.</summary>
            [JsonPropertyName("max_iter")]
            public required int MaxIter
            {
                get; init;
            }
        }
    }
}
