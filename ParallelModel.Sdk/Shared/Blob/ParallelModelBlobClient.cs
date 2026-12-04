using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.Internal;
using System.Net.Http.Headers;

namespace ParallelModel.Sdk.Shared.Blob;

/// <summary>
/// Provides operations for uploading, updating, downloading and deleting blobs associated with a model.
/// </summary>
public sealed class ParallelModelBlobClient
{
    /// <summary>
    /// The underlying client used to send blob requests.
    /// </summary>
    private readonly ParallelModelClient _client;
    /// <summary>
    /// Initializes a blob client using the specified ParallelModel client.
    /// </summary>
    /// <param name="client">The underlying ParallelModel client.</param>
    internal ParallelModelBlobClient(ParallelModelClient client) => _client = client;

    /// <summary>
    /// Uploads a local file as a new blob associated with the specified model.
    /// </summary>
    /// <param name="modelId">The non-empty identifier of the model.</param>
    /// <param name="filePath">The path of the local file to upload.</param>
    /// <param name="encryptionKey">The encryption key supplied with the blob request.</param>
    /// <param name="name">The name of the blob record.</param>
    /// <param name="description">The description of the blob record, which may be empty.</param>
    /// <param name="recordType">The record type of the blob.</param>
    /// <param name="accessTier">The storage access tier of the blob.</param>
    /// <param name="tags">The tags associated with the blob, if provided.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the upload response.</returns>
    /// <exception cref="ParallelModelConfigurationException">The model identifier is empty or the request configuration is invalid.</exception>
    /// <exception cref="ParallelModelFileTransferException">The source file path is invalid, the file does not exist, or the file cannot be read.</exception>
    public Task<ParallelModelResponse> UploadAsync(
        Guid modelId,
        string filePath,
        string encryptionKey,
        string name,
        string description = "",
        string recordType = "Generic",
        string accessTier = "Hot",
        IEnumerable<string>? tags = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => WriteAsync(
            method: HttpMethod.Post,
            endpoint: Endpoint(modelId, "upload"),
            filePath: filePath,
            encryptionKey: encryptionKey,
            name: name,
            description: description,
            recordType: recordType,
            accessTier: accessTier,
            tags: tags,
            timeout: timeout,
            cancellationToken: cancellationToken);

    /// <summary>
    /// Updates an existing blob with a local file and the supplied metadata.
    /// </summary>
    /// <param name="modelId">The non-empty identifier of the model.</param>
    /// <param name="blobId">The non-empty identifier of the blob.</param>
    /// <param name="filePath">The path of the local file to upload.</param>
    /// <param name="encryptionKey">The encryption key supplied with the blob request.</param>
    /// <param name="name">The name of the blob record.</param>
    /// <param name="description">The description of the blob record, which may be empty.</param>
    /// <param name="recordType">The record type of the blob.</param>
    /// <param name="accessTier">The storage access tier of the blob.</param>
    /// <param name="tags">The tags associated with the blob, if provided.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the update response.</returns>
    /// <exception cref="ParallelModelConfigurationException">An identifier is empty or the request configuration is invalid.</exception>
    /// <exception cref="ParallelModelFileTransferException">The source file path is invalid, the file does not exist, or the file cannot be read.</exception>
    public Task<ParallelModelResponse> UpdateAsync(
        Guid modelId,
        Guid blobId,
        string filePath,
        string encryptionKey,
        string name,
        string description = "",
        string recordType = "Generic",
        string accessTier = "Hot",
        IEnumerable<string>? tags = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => WriteAsync(
            method: HttpMethod.Put,
            endpoint: Endpoint(modelId, "update", blobId),
            filePath: filePath,
            encryptionKey: encryptionKey,
            name: name,
            description: description,
            recordType: recordType,
            accessTier: accessTier,
            tags: tags,
            timeout: timeout,
            cancellationToken: cancellationToken);

    /// <summary>
    /// Sends a request to delete the specified blob.
    /// </summary>
    /// <param name="modelId">The non-empty identifier of the model.</param>
    /// <param name="blobId">The non-empty identifier of the blob.</param>
    /// <param name="encryptionKey">The encryption key supplied with the blob request.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the deletion response.</returns>
    /// <exception cref="ParallelModelConfigurationException">The model or blob identifier is empty.</exception>
    public Task<ParallelModelResponse> DeleteAsync(Guid modelId, Guid blobId,
        string encryptionKey, TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => _client
        .DeleteAsync(
            endpoint: Endpoint(modelId, "delete", blobId),
            headers: EncryptionHelper.CreateHeaders(encryptionKey),
            timeout: timeout,
            cancellationToken: cancellationToken);

    /// <summary>
    /// Downloads the specified blob into a byte array.
    /// </summary>
    /// <param name="modelId">The non-empty identifier of the model.</param>
    /// <param name="blobId">The non-empty identifier of the blob.</param>
    /// <param name="encryptionKey">The encryption key supplied with the blob request.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the downloaded bytes.</returns>
    /// <exception cref="ParallelModelConfigurationException">The model or blob identifier is empty.</exception>
    /// <exception cref="ParallelModelTransportException">An HTTP request exception occurs while reading the response content.</exception>
    public async Task<byte[]> DownloadBytesAsync(Guid modelId, Guid blobId,
        string encryptionKey, TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => (await DownloadWithMetadataAsync(modelId, blobId, encryptionKey, timeout, cancellationToken)
            .ConfigureAwait(false)).Bytes;

    /// <summary>
    /// Downloads a blob and obtains its file name from the response content disposition, when available.
    /// </summary>
    /// <param name="modelId">The non-empty identifier of the model.</param>
    /// <param name="blobId">The non-empty identifier of the blob.</param>
    /// <param name="encryptionKey">The encryption key supplied with the blob request.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the downloaded bytes and the optional file name.</returns>
    /// <exception cref="ParallelModelConfigurationException">The model or blob identifier is empty.</exception>
    /// <exception cref="ParallelModelTransportException">An HTTP request exception occurs while reading the response content.</exception>
    internal async Task<(byte[] Bytes, string? FileName)> DownloadWithMetadataAsync(Guid modelId, Guid blobId,
        string encryptionKey, TimeSpan? timeout = null, CancellationToken cancellationToken = default)
    {
        string endpoint = Endpoint(modelId, "download", blobId);
        Dictionary<string, string> headers = DownloadHeaders(encryptionKey);
        using CancellationTokenSource cancellationTokenSource = _client.CreateTimeoutToken(timeout, cancellationToken);
        using var response = await _client.SendCoreAsync(HttpMethod.Get, endpoint, null, null, headers,
            cancellationTokenSource.Token).ConfigureAwait(false);
        try
        {
            byte[] bytes = await response.Content.ReadAsByteArrayAsync(cancellationTokenSource.Token).ConfigureAwait(false);
            var disposition = response.Content.Headers.ContentDisposition;
            string? fileName = (disposition?.FileNameStar ?? disposition?.FileName)?.Trim('"');
            return (bytes, fileName);
        }
        catch (HttpRequestException ex)
        {
            throw new ParallelModelTransportException("Blob download was interrupted.", ex);
        }
    }

    /// <summary>
    /// Downloads a blob to a local file and returns the resolved destination path.
    /// </summary>
    /// <param name="modelId">The non-empty identifier of the model.</param>
    /// <param name="blobId">The non-empty identifier of the blob.</param>
    /// <param name="encryptionKey">The encryption key supplied with the blob request.</param>
    /// <param name="destinationPath">The local destination file path. Its parent directory must already exist.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the absolute path to the downloaded file.</returns>
    /// <exception cref="ParallelModelConfigurationException">An identifier is empty or the destination path is invalid.</exception>
    /// <exception cref="ParallelModelFileTransferException">The destination directory does not exist or a file system error prevents writing the blob.</exception>
    /// <remarks>The content is first written to a temporary file in the destination directory. An existing destination file is overwritten after the download succeeds.</remarks>
    public async Task<string> DownloadToFileAsync(
        Guid modelId,
        Guid blobId,
        string encryptionKey,
        string destinationPath,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        string endpoint = Endpoint(modelId, "download", blobId);
        Dictionary<string, string> headers = DownloadHeaders(encryptionKey);
        if (string.IsNullOrWhiteSpace(destinationPath))
            throw new ParallelModelConfigurationException("destinationPath must be a non-empty file path.");
        string target;
        try
        {
            target = Path.GetFullPath(destinationPath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new ParallelModelConfigurationException("Invalid blob destination path.");
        }
        string parent = Path.GetDirectoryName(target)!;
        if (!Directory.Exists(parent))
            throw new ParallelModelFileTransferException("Destination directory does not exist; create it before downloading.");

        string? temporary = null;
        try
        {
            CancellationTokenSource cancellationTokenSource = _client
                .CreateTimeoutToken(timeout, cancellationToken);
            HttpResponseMessage httpResponseMessage = await _client
                .SendCoreAsync(HttpMethod.Get, endpoint, null, null, headers, cancellationTokenSource.Token)
                .ConfigureAwait(false);
            temporary = Path.Combine(parent, $".parallelmodel-{Guid.NewGuid():N}.part");
            await using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 81920, FileOptions.Asynchronous))
            {
                await httpResponseMessage.Content.CopyToAsync(file, cancellationTokenSource.Token).ConfigureAwait(false);
                await file.FlushAsync(cancellationTokenSource.Token).ConfigureAwait(false);
            }
            File.Move(temporary, target, overwrite: true);
            temporary = null;
            return target;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ParallelModelFileTransferException("Unable to write the downloaded blob to disk.", ex);
        }
        finally
        {
            if (temporary is not null)
            {
                try
                {
                    File.Delete(temporary);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    /// <summary>
    /// Validates the upload source and metadata and sends a multipart blob write request.
    /// </summary>
    /// <param name="method">The HTTP method used to send the request.</param>
    /// <param name="endpoint">The relative endpoint of the request.</param>
    /// <param name="filePath">The path of the local file to upload.</param>
    /// <param name="encryptionKey">The encryption key supplied with the blob request.</param>
    /// <param name="name">The name of the blob record.</param>
    /// <param name="description">The description of the blob record, which may be empty.</param>
    /// <param name="recordType">The record type of the blob.</param>
    /// <param name="accessTier">The storage access tier of the blob.</param>
    /// <param name="tags">The tags associated with the blob, if provided.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the response to the write request.</returns>
    /// <exception cref="ParallelModelConfigurationException">The request configuration is invalid.</exception>
    /// <exception cref="ParallelModelFileTransferException">The source path is invalid, the file is missing, or the file cannot be read.</exception>
    private Task<ParallelModelResponse> WriteAsync(
        HttpMethod method,
        string endpoint,
        string filePath,
        string encryptionKey,
        string name,
        string description,
        string recordType,
        string accessTier,
        IEnumerable<string>? tags,
        TimeSpan? timeout,
        CancellationToken cancellationToken)
    {
        Dictionary<string, string> headers = EncryptionHelper.CreateHeaders(encryptionKey);
        string filename;
        try
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ParallelModelFileTransferException("File path must not be empty.");
            filename = Path.GetFullPath(filePath);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new ParallelModelFileTransferException("Invalid upload file path.", ex);
        }
        if (!File.Exists(filename))
            throw new ParallelModelFileTransferException("Upload source file does not exist or is not a regular file.");
        string safeName = ValidationHelper.Required(name, nameof(name));
        string safeType = ValidationHelper.Required(recordType, nameof(recordType));
        string safeTier = ValidationHelper.Required(accessTier, nameof(accessTier));
        if (description is null)
            throw new ParallelModelConfigurationException("description must be a string (may be empty).");
        string[] safeTags = tags?.Select(tag => ValidationHelper.Required(tag, "tag")).ToArray() ?? [];
        return _client.SendContentAsync(method, endpoint,
            () =>
            {
                try
                {
                    return CreateMultipart(filename, safeName, description, safeType, safeTier, safeTags);
                }
                catch (IOException ex) { throw new ParallelModelFileTransferException("Unable to read upload source file.", ex); }
                catch (UnauthorizedAccessException ex) { throw new ParallelModelFileTransferException("Unable to access upload source file.", ex); }
            },
            headers: headers, timeout: timeout, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Creates multipart form content containing the blob metadata and local file.
    /// </summary>
    /// <param name="path">The path of the local file to include.</param>
    /// <param name="name">The name of the blob record.</param>
    /// <param name="description">The description of the blob record, which may be empty.</param>
    /// <param name="recordType">The record type of the blob.</param>
    /// <param name="accessTier">The storage access tier of the blob.</param>
    /// <param name="tags">The tags associated with the blob, if provided.</param>
    /// <returns>The multipart form content containing the metadata and file stream.</returns>
    private static MultipartFormDataContent CreateMultipart(
        string path,
        string name,
        string description,
        string recordType,
        string accessTier,
        IEnumerable<string> tags)
    {
        MultipartFormDataContent multipartFormDataContent = new MultipartFormDataContent();
        try
        {
            multipartFormDataContent.Add(new StringContent(name), "Name");
            multipartFormDataContent.Add(new StringContent(description), "Description");
            multipartFormDataContent.Add(new StringContent(recordType), "RecordType");
            multipartFormDataContent.Add(new StringContent(accessTier), "AccessTier");
            foreach (string tag in tags)
                multipartFormDataContent.Add(new StringContent(tag), "Tags");
            FileStream fileStream = File.OpenRead(path);
            StreamContent streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = MediaTypeHeaderValue.Parse(MimeTypeHelper.GuessMimeType(path));
            multipartFormDataContent.Add(streamContent, "File", Path.GetFileName(path));
            return multipartFormDataContent;
        }
        catch
        {
            multipartFormDataContent.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Constructs the relative endpoint for a model blob operation.
    /// </summary>
    /// <param name="modelId">The non-empty identifier of the model.</param>
    /// <param name="action">The blob operation name.</param>
    /// <param name="blobId">The optional identifier of the blob targeted by the operation.</param>
    /// <returns>The relative blob endpoint.</returns>
    /// <exception cref="ParallelModelConfigurationException">The model or blob identifier is empty.</exception>
    private static string Endpoint(
        Guid modelId,
        string action,
        Guid? blobId = null)
    {
        if (modelId == Guid.Empty)
            throw new ParallelModelConfigurationException("modelId must be a non-empty UUID.");
        if (blobId == Guid.Empty)
            throw new ParallelModelConfigurationException("blobId must be a non-empty UUID.");
        string prefix = $"api/v1/shared/model/{modelId:D}/blob";
        return blobId.HasValue ? $"{prefix}/{blobId.Value:D}/{action}" : $"{prefix}/{action}";
    }

    /// <summary>
    /// Creates the encryption and Accept headers for a blob download.
    /// </summary>
    /// <param name="encryptionKey">The encryption key supplied with the blob request.</param>
    /// <returns>The headers to send with the download request.</returns>
    private static Dictionary<string, string> DownloadHeaders(string encryptionKey)
    {
        Dictionary<string, string> headers = EncryptionHelper.CreateHeaders(encryptionKey);
        headers["Accept"] = "*/*";
        return headers;
    }
}
