using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Shared.Blob.Models;

public sealed record ParallelModelBlobResponseModel
{
    [JsonPropertyName("id")]
    public Guid Id
    {
        get; init;
    }

    [JsonPropertyName("model_id")]
    public Guid ModelId
    {
        get; init;
    }

    [JsonPropertyName("application_id")]
    public Guid ApplicationId
    {
        get; init;
    }

    [JsonPropertyName("name")]
    public string? Name
    {
        get; init;
    }

    [JsonPropertyName("description")]
    public string? Description
    {
        get; init;
    }

    [JsonPropertyName("blob_name")]
    public string? BlobName
    {
        get; init;
    }

    [JsonPropertyName("container_name")]
    public string? ContainerName
    {
        get; init;
    }

    [JsonPropertyName("storage_account_name")]
    public string? StorageAccountName
    {
        get; init;
    }

    [JsonPropertyName("blob_version_id")]
    public string? BlobVersionId
    {
        get; init;
    }

    [JsonPropertyName("file_size_bytes")]
    public long FileSizeBytes
    {
        get; init;
    }

    [JsonPropertyName("record_status")]
    public string? RecordStatus
    {
        get; init;
    }

    [JsonPropertyName("record_type")]
    public string? RecordType
    {
        get; init;
    }

    [JsonPropertyName("extension_type")]
    public string? ExtensionType
    {
        get; init;
    }

    [JsonPropertyName("access_tier")]
    public string? AccessTier
    {
        get; init;
    }

    [JsonPropertyName("is_encrypted")]
    public bool? IsEncrypted
    {
        get; init;
    }

    [JsonPropertyName("encryption_algorithm_name")]
    public string? EncryptionAlgorithmName
    {
        get; init;
    }

    [JsonPropertyName("created_by")]
    public string? CreatedBy
    {
        get; init;
    }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt
    {
        get; init;
    }

    [JsonPropertyName("modified_by")]
    public string? ModifiedBy
    {
        get; init;
    }

    [JsonPropertyName("modified_at")]
    public DateTimeOffset ModifiedAt
    {
        get; init;
    }

    [JsonPropertyName("is_deleted")]
    public bool IsDeleted
    {
        get; init;
    }

    [JsonPropertyName("deleted_by")]
    public string? DeletedBy
    {
        get; init;
    }

    [JsonPropertyName("deleted_at")]
    public DateTimeOffset? DeletedAt
    {
        get; init;
    }

    [JsonPropertyName("last_access_by")]
    public string? LastAccessBy
    {
        get; init;
    }

    [JsonPropertyName("last_access_at")]
    public DateTimeOffset? LastAccessAt
    {
        get; init;
    }

    [JsonPropertyName("tags")]
    public List<string>? Tags
    {
        get; init;
    }
}