using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Predict.Models.Requests;

public sealed class PredictJobSendRequestModel : IParallelModelPredictSendRequest
{
    [JsonPropertyName("model_id")]
    public Guid? ModelId { get; init; }

    [JsonPropertyName("request_id")]
    public Guid? RequestId { get; init; }

    [JsonPropertyName("input")]
    [Required]
    public required PredictInputModel Input { get; init; }

    [JsonPropertyName("request_timeout_seconds")]
    [Range(1, 3600)]
    public int RequestTimeoutSeconds { get; init; } = 200;

    public sealed class PredictInputModel : IValidatableObject
    {
        [JsonPropertyName("model_blob_id")]
        [Required]
        public required Guid ModelBlobId { get; init; }

        [JsonPropertyName("model_file_path")]
        public string? ModelFilePath { get; init; }

        [JsonPropertyName("input_values")]
        [Required]
        [MinLength(1)]
        public required List<Dictionary<string, JsonElement>> InputValues { get; init; }

        [JsonPropertyName("inference_type")]
        [Required]
        public required string InferenceType { get; init; }

        [JsonPropertyName("feature_columns")]
        [Required]
        [MinLength(1)]
        public required List<string> FeatureColumns { get; init; }

        [JsonPropertyName("data_type")]
        [Required]
        public required string DataType { get; init; }

        [JsonPropertyName("input_layout")]
        [Required]
        public string InputLayout { get; init; } = "auto";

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
