namespace ParallelModel.Sdk.Shared.Model.Models;

/// <summary>
/// Represents the model metadata returned by the model API.
/// </summary>
public sealed class ParallelModelModelResponseModel
{
    /// <summary>
    /// Gets or sets the model identifier.
    /// </summary>
    public Guid Id { get; set; }
    /// <summary>
    /// Gets or sets the identifier of the associated subscription.
    /// </summary>
    public string SubscriptionId { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the name of the model.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the description of the model.
    /// </summary>
    public string? Description { get; set; }
    /// <summary>
    /// Gets or sets the type of the model.
    /// </summary>
    public ModelType ModelType { get; set; }
    /// <summary>
    /// Gets or sets the environment of the model.
    /// </summary>
    public ModelEnvironment Environment { get; set; }
    /// <summary>
    /// Gets or sets the status of the model.
    /// </summary>
    public ModelStatus Status { get; set; }
    /// <summary>
    /// Gets or sets whether the model is marked as live.
    /// </summary>
    public bool IsLive { get; set; }
    /// <summary>
    /// Gets or sets whether the model is marked as connected.
    /// </summary>
    public bool IsConnected { get; set; }
    /// <summary>
    /// Gets or sets the configured model access types.
    /// </summary>
    public ModelAccessType AccessTypes { get; set; }
    /// <summary>
    /// Gets or sets the last access timestamp, if available.
    /// </summary>
    public DateTimeOffset? LastAccessedAt { get; set; }
    /// <summary>
    /// Gets or sets the identifier or name of the last accessor.
    /// </summary>
    public string? LastAccessedBy { get; set; }
    /// <summary>
    /// Gets or sets the most recent access type, if available.
    /// </summary>
    public ModelAccessType? LastAccessType { get; set; }
    /// <summary>
    /// Gets or sets the last connection timestamp, if available.
    /// </summary>
    public DateTimeOffset? LastConnectedAt { get; set; }
    /// <summary>
    /// Gets or sets the creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
    /// <summary>
    /// Gets or sets the last modification timestamp.
    /// </summary>
    public DateTimeOffset LastModifiedAt { get; set; }
    /// <summary>
    /// Gets or sets whether the model is marked as deleted.
    /// </summary>
    public bool IsDeleted { get; set; }
    /// <summary>
    /// Gets or sets the deletion timestamp, if available.
    /// </summary>
    public DateTimeOffset? DeletedAt { get; set; }
    /// <summary>
    /// Gets or sets the identifier of the user who deleted the model, if available.
    /// </summary>
    public string? DeletedByUserId { get; set; }
}
