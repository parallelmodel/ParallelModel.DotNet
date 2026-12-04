using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Shared.Blob.Models;

/// <summary>
/// Represents blob metadata returned by the API.
/// </summary>
public sealed record ParallelModelBlobResponseModel
{
    /// <summary>
    /// Gets or initializes the blob record identifier.
    /// </summary>
    [JsonPropertyName("id")]
    public Guid Id
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the identifier of the associated model.
    /// </summary>
    [JsonPropertyName("model_id")]
    public Guid ModelId
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the identifier of the associated application.
    /// </summary>
    [JsonPropertyName("application_id")]
    public Guid ApplicationId
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the name of the blob record.
    /// </summary>
    [JsonPropertyName("name")]
    public string? Name
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the description of the blob record.
    /// </summary>
    [JsonPropertyName("description")]
    public string? Description
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the storage blob name.
    /// </summary>
    [JsonPropertyName("blob_name")]
    public string? BlobName
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the storage container name.
    /// </summary>
    [JsonPropertyName("container_name")]
    public string? ContainerName
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the storage account name.
    /// </summary>
    [JsonPropertyName("storage_account_name")]
    public string? StorageAccountName
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the storage blob version identifier.
    /// </summary>
    [JsonPropertyName("blob_version_id")]
    public string? BlobVersionId
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the file size in bytes.
    /// </summary>
    [JsonPropertyName("file_size_bytes")]
    public long FileSizeBytes
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the status of the blob record.
    /// </summary>
    [JsonPropertyName("record_status")]
    public string? RecordStatus
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the type of the blob record.
    /// </summary>
    [JsonPropertyName("record_type")]
    public string? RecordType
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the file extension type.
    /// </summary>
    [JsonPropertyName("extension_type")]
    public string? ExtensionType
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the storage access tier.
    /// </summary>
    [JsonPropertyName("access_tier")]
    public string? AccessTier
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes whether the blob is encrypted, if specified.
    /// </summary>
    [JsonPropertyName("is_encrypted")]
    public bool? IsEncrypted
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the name of the encryption algorithm.
    /// </summary>
    [JsonPropertyName("encryption_algorithm_name")]
    public string? EncryptionAlgorithmName
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the identifier or name of the creator.
    /// </summary>
    [JsonPropertyName("created_by")]
    public string? CreatedBy
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the creation timestamp.
    /// </summary>
    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the identifier or name of the last modifier.
    /// </summary>
    [JsonPropertyName("modified_by")]
    public string? ModifiedBy
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the last modification timestamp.
    /// </summary>
    [JsonPropertyName("modified_at")]
    public DateTimeOffset ModifiedAt
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes whether the blob record is marked as deleted.
    /// </summary>
    [JsonPropertyName("is_deleted")]
    public bool IsDeleted
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the identifier or name of the user who deleted the record.
    /// </summary>
    [JsonPropertyName("deleted_by")]
    public string? DeletedBy
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the deletion timestamp, if available.
    /// </summary>
    [JsonPropertyName("deleted_at")]
    public DateTimeOffset? DeletedAt
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the identifier or name of the last accessor.
    /// </summary>
    [JsonPropertyName("last_access_by")]
    public string? LastAccessBy
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the last access timestamp, if available.
    /// </summary>
    [JsonPropertyName("last_access_at")]
    public DateTimeOffset? LastAccessAt
    {
        get; init;
    }

    /// <summary>
    /// Gets or initializes the tags associated with the blob record.
    /// </summary>
    [JsonPropertyName("tags")]
    public List<string>? Tags
    {
        get; init;
    }
}