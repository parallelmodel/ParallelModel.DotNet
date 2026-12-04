namespace ParallelModel.Sdk.Shared.Model.Models;

public sealed class ParallelModelModelResponseModel
{
    public Guid Id { get; set; }
    public string SubscriptionId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ModelType ModelType { get; set; }
    public ModelEnvironment Environment { get; set; }
    public ModelStatus Status { get; set; }
    public bool IsLive { get; set; }
    public bool IsConnected { get; set; }
    public ModelAccessType AccessTypes { get; set; }
    public DateTimeOffset? LastAccessedAt { get; set; }
    public string? LastAccessedBy { get; set; }
    public ModelAccessType? LastAccessType { get; set; }
    public DateTimeOffset? LastConnectedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset LastModifiedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string? DeletedByUserId { get; set; }
}
