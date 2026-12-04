using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Impute.Models.Requests
{
    /// <summary>Represents the submission request for an IterativeImputer job.</summary>
    public sealed class IterativeImputerJobSendRequestModel : IParallelModelImputeSendRequest
    {
        /// <summary>Gets or sets the input data and algorithm configuration for the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required IterativeImputerInputModel Input
        {
            get; init;
        }

        /// <summary>Gets or sets the requested output artifact metadata.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelImputeOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets or sets the requested job timeout in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for IterativeImputer.</summary>
        public sealed class IterativeImputerInputModel : IValidatableObject
        {
            /// <summary>Gets or sets the identifier of the blob containing the input data.</summary>
            [JsonPropertyName("input_blob_id")]
            [Required]
            public required Guid InputBlobId
            {
                get; init;
            }

            /// <summary>Gets or sets the identifier of the estimator or algorithm to execute.</summary>
            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType
            {
                get; init;
            }

            /// <summary>Gets or sets the algorithm-specific estimator parameters.</summary>
            [JsonPropertyName("classifier_params")]
            [Required]
            public required IterativeImputerClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            /// <summary>Gets or sets the data type designation supplied to the job.</summary>
            [JsonPropertyName("data_type")]
            [Required]
            public required string DataType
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

            /// <summary>Gets or sets the tokens treated as missing values in the input data.</summary>
            [JsonPropertyName("missing_tokens")]
            [Required]
            public required List<string> MissingTokens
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

            /// <summary>Gets or sets whether columns not selected for imputation are retained.</summary>
            [JsonPropertyName("keep_other_columns")]
            [Required]
            public required bool KeepOtherColumns { get; init; } = true;


            /// <summary>Gets or sets the evaluation configuration or data associated with the job.</summary>
            [JsonPropertyName("evaluation")]
            [Required]
            public required IterativeImputerEvaluationModel Evaluation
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

        /// <summary>Contains the algorithm parameters for IterativeImputerClassifier.</summary>
        public sealed class IterativeImputerClassifierParamsModel
        {
            /// <summary>Gets or sets the maximum number of iterations.</summary>
            [JsonPropertyName("max_iter")]
            public required int MaxIter
            {
                get; init;
            }

            /// <summary>Gets or sets the strategy used for initial missing-value imputation.</summary>
            [JsonPropertyName("initial_strategy")]
            [Required]
            public required string InitialStrategy
            {
                get; init;
            }

            /// <summary>Gets or sets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            public required int RandomState
            {
                get; init;
            }

            /// <summary>Gets or sets whether missing-value indicator features are included in the output.</summary>
            [JsonPropertyName("add_indicator")]
            public required bool AddIndicator
            {
                get; init;
            }
        }

        /// <summary>Contains evaluation settings for IterativeImputer.</summary>
        public sealed class IterativeImputerEvaluationModel
        {
            /// <summary>Gets or sets the size or proportion of the test partition as specified by the value.</summary>
            [JsonPropertyName("test_size")]
            public required double TestSize
            {
                get; init;
            }

            /// <summary>Gets or sets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            public required int RandomState
            {
                get; init;
            }

            /// <summary>Gets or sets whether data is shuffled.</summary>
            [JsonPropertyName("shuffle")]
            public required bool Shuffle
            {
                get; init;
            }
        }
    }
}