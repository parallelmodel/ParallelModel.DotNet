using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Shared.Model.Models;

/// <summary>
/// Represents the configuration supplied when creating a model.
/// </summary>
public sealed class ParallelModelCreateRequestModel
{
    /// <summary>
    /// Gets or sets the name of the model.
    /// </summary>
    [Required]
    [MaxLength(200)]
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description of the model.
    /// </summary>
    [MaxLength(2000)]
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the type of the model.
    /// </summary>
    [JsonPropertyName("modelType")]
    public ModelType ModelType { get; set; } = ModelType.MachineLearning;
    /// <summary>
    /// Gets or sets the environment of the model.
    /// </summary>
    [JsonPropertyName("environment")]
    public ModelEnvironment Environment { get; set; } = ModelEnvironment.Development;
    /// <summary>
    /// Gets or sets the status of the model.
    /// </summary>
    [JsonPropertyName("status")]
    public ModelStatus Status { get; set; } = ModelStatus.Enabled;
    /// <summary>
    /// Gets or sets whether the model is marked as live.
    /// </summary>
    [JsonPropertyName("isLive")]
    public bool IsLive { get; set; } = false;
    /// <summary>
    /// Gets or sets the configured model access types.
    /// </summary>
    [JsonPropertyName("accessTypes")]
    public ModelAccessType AccessTypes { get; set; } = ModelAccessType.None;
}
