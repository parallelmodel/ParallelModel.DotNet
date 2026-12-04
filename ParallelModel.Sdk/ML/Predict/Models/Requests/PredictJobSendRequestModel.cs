using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Predict.Models.Requests;

/// <summary>Represents the submission request for a ParallelModel predict job.</summary>
public sealed class PredictJobSendRequestModel : IParallelModelPredictSendRequest
{
    /// <summary>Gets or sets the identifier of the ParallelModel model.</summary>
    [JsonPropertyName("model_id")]
    public Guid? ModelId { get; init; }

    /// <summary>Gets or sets the identifier associated with the inference request.</summary>
    [JsonPropertyName("request_id")]
    public Guid? RequestId { get; init; }

    /// <summary>Gets or sets the model reference, feature schema and values supplied for inference.</summary>
    [JsonPropertyName("input")]
    [Required]
    public required PredictInputModel Input { get; init; }

    /// <summary>Gets or sets the requested job timeout, in seconds.</summary>
    [JsonPropertyName("request_timeout_seconds")]
    [Range(1, 3600)]
    public int RequestTimeoutSeconds { get; init; } = 200;

    /// <summary>Contains the input data and algorithm configuration for ParallelModel predict.</summary>
    public sealed class PredictInputModel : IValidatableObject
    {
        /// <summary>Gets or sets the identifier of the blob containing the trained model.</summary>
        [JsonPropertyName("model_blob_id")]
        [Required]
        public required Guid ModelBlobId { get; init; }

        /// <summary>Gets or sets the path of the model file supplied for inference.</summary>
        [JsonPropertyName("model_file_path")]
        public string? ModelFilePath { get; init; }

        /// <summary>Gets or sets the input records supplied for inference.</summary>
        [JsonPropertyName("input_values")]
        [Required]
        [MinLength(1)]
        public required List<Dictionary<string, JsonElement>> InputValues { get; init; }

        /// <summary>Gets or sets the requested inference operation.</summary>
        [JsonPropertyName("inference_type")]
        [Required]
        public required string InferenceType { get; init; }

        /// <summary>Gets or sets the names of columns used as input features.</summary>
        [JsonPropertyName("feature_columns")]
        [Required]
        [MinLength(1)]
        public required List<string> FeatureColumns { get; init; }

        /// <summary>Gets or sets the data type designation supplied to the job.</summary>
        [JsonPropertyName("data_type")]
        [Required]
        public required string DataType { get; init; }

        /// <summary>Gets or sets the layout of the inference input values.</summary>
        [JsonPropertyName("input_layout")]
        [Required]
        public string InputLayout { get; init; } = "auto";

        /// <summary>Checks the input configuration for validation errors.</summary>
        /// <param name="validationContext">The context in which validation is performed.</param>
        /// <returns>The validation errors identified in the input configuration.</returns>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ModelBlobId == Guid.Empty)
            {
                yield return new ValidationResult(
                    "model_blob_id must be a valid, non-empty GUID.",
                    [nameof(ModelBlobId)]);
            }

            if (InferenceType is not ("Auto" or "Predict" or "PredictProba" or "DecisionFunction" or "Transform"))
            {
                yield return new ValidationResult(
                    "Unsupported inference_type.",
                    [nameof(InferenceType)]);
            }

            if (DataType is not ("numeric" or "text"))
            {
                yield return new ValidationResult(
                    "data_type must be numeric or text.",
                    [nameof(DataType)]);
            }
        }
    }
}
