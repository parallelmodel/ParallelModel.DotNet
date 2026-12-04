using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Shared.Model.Models;

public sealed class ParallelModelCreateRequestModel
{
    [Required]
    [MaxLength(200)]
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(2000)]
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("modelType")]
    public ModelType ModelType { get; set; } = ModelType.MachineLearning;
    [JsonPropertyName("environment")]
    public ModelEnvironment Environment { get; set; } = ModelEnvironment.Development;
    [JsonPropertyName("status")]
    public ModelStatus Status { get; set; } = ModelStatus.Enabled;
    [JsonPropertyName("isLive")]
    public bool IsLive { get; set; } = false;
    [JsonPropertyName("accessTypes")]
    public ModelAccessType AccessTypes { get; set; } = ModelAccessType.None;
}
