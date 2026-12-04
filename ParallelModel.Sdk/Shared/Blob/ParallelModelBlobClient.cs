using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.Internal;
using System.Net.Http.Headers;

namespace ParallelModel.Sdk.Shared.Blob;

public sealed class ParallelModelBlobClient
{
    private readonly ParallelModelClient _client;
    internal ParallelModelBlobClient(ParallelModelClient client) => _client = client;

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

    public Task<ParallelModelResponse> DeleteAsync(Guid modelId, Guid blobId,
        string encryptionKey, TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => _client
        .DeleteAsync(
            endpoint: Endpoint(modelId, "delete", blobId),
            headers: EncryptionHelper.CreateHeaders(encryptionKey),
            timeout: timeout,
            cancellationToken: cancellationToken);

    public async Task<byte[]> DownloadBytesAsync(Guid modelId, Guid blobId,
        string encryptionKey, TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => (await DownloadWithMetadataAsync(modelId, blobId, encryptionKey, timeout, cancellationToken)
            .ConfigureAwait(false)).Bytes;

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

    private static Dictionary<string, string> DownloadHeaders(string encryptionKey)
    {
        Dictionary<string, string> headers = EncryptionHelper.CreateHeaders(encryptionKey);
        headers["Accept"] = "*/*";
        return headers;
    }
}
