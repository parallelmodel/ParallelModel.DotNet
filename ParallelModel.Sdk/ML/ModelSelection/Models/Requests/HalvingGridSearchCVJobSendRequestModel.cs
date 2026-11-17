using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.ModelSelection.Models.Requests
{

    public sealed class HalvingGridSearchCVJobSendRequestModel : IParallelModelModelSelectionSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required HalvingGridSearchCVInputModel Input { get; init; }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelModelSelectionOutputModel Output { get; init; }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;





        public sealed class HalvingGridSearchCVInputModel : IValidatableObject
        {

            [JsonPropertyName("input_blob_id")]
            public required Guid InputBlobId { get; init; }

            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns { get; init; }

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat { get; init; }

            [JsonPropertyName("algorithm_type")]
            [Required]
            public required string AlgorithmType { get; init; }

            [JsonPropertyName("algorithm_params")]
            [Required]
            public required HalvingGridSearchCVAlgorithmParamsModel AlgorithmParams { get; init; }

            [JsonPropertyName("evaluation")]
            public object? Evaluation { get; init; }

            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs { get; init; }

            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn { get; init; }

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

        public sealed class HalvingGridSearchCVAlgorithmParamsModel
        {

            [JsonPropertyName("estimator")]
            public required HalvingGridSearchCVAlgorithmParamsEstimatorModel Estimator { get; init; }

            [JsonPropertyName("cv")]
            public required int Cv { get; init; }

            [JsonPropertyName("n_jobs")]
            public required int NJobs { get; init; }

            [JsonPropertyName("param_grid")]
            public required HalvingGridSearchCVAlgorithmParamsParamGridModel ParamGrid { get; init; }
        }

        public sealed class HalvingGridSearchCVAlgorithmParamsEstimatorModel
        {

            [JsonPropertyName("type")]
            public required string Type { get; init; }

            [JsonPropertyName("params")]
            public required HalvingGridSearchCVAlgorithmParamsEstimatorModelParamsModel Params { get; init; }
        }

        public sealed class HalvingGridSearchCVAlgorithmParamsParamGridModel
        {

            [JsonPropertyName("C")]
            public required List<double> C { get; init; }
        }

        public sealed class HalvingGridSearchCVAlgorithmParamsEstimatorModelParamsModel
        {

            [JsonPropertyName("max_iter")]
            public required int MaxIter { get; init; }
        }
    }
}
