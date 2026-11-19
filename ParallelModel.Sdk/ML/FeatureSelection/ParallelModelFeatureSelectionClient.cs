using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.FeatureSelection.Models;
using ParallelModel.Sdk.ML.FeatureSelection.Models.Requests;

namespace ParallelModel.Sdk.ML.FeatureSelection;

public sealed class ParallelModelFeatureSelectionClient
{
    private const string ComputeSizeHeader = "X-ParallelModel-Compute-Size";
    private const string InputKeyHeader = "X-ParallelModel-Encryption-Key-Input1";
    private const string OutputKeyHeader = "X-ParallelModel-Encryption-Key-Output1";
    private readonly ParallelModelClient _client;

    internal ParallelModelFeatureSelectionClient(ParallelModelClient client)
        => _client = client ?? throw new ArgumentNullException(nameof(client));

    public async Task<ParallelModelFeatureSelectionSendResponseModel> SendAsync<TRequest>(
        Guid modelId,
        TRequest request,
        string computeSize,
        string inputEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        where TRequest : class, IParallelModelFeatureSelectionSendRequest
    {
        ArgumentNullException.ThrowIfNull(request);
        ParallelModelResponse response = await _client.PostAsync(
            endpoint: ModelEndpoint(modelId) + "/send",
            jsonPayload: request,
            headers: CreateHeaders(computeSize,
                inputEncryptionKey: inputEncryptionKey,
                outputEncryptionKey: outputEncryptionKey),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParallelModelFeatureSelectionSendResponseModel.FromJson(response.Text);
    }

    public async Task<ParallelModelFeatureSelectionCancelResponseModel> CancelAsync(
        Guid modelId,
        Guid jobId,
        string computeSize,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ParallelModelResponse response = await _client.PostAsync(
            endpoint: JobEndpoint(modelId, jobId, "cancel"),
            headers: CreateHeaders(computeSize),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParallelModelFeatureSelectionCancelResponseModel.FromJson(response.Text);
    }

    public async Task<ParallelModelFeatureSelectionStatusResponseModel> StatusAsync(
        Guid modelId,
        Guid jobId,
        string computeSize,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ParallelModelResponse response = await _client.GetAsync(
            endpoint: JobEndpoint(modelId, jobId, "status"),
            headers: CreateHeaders(computeSize),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParallelModelFeatureSelectionStatusResponseModel.FromJson(response.Text);
    }

    public async Task<IReadOnlyList<ParallelModelFeatureSelectionLogResponseModel>> LogAsync(
        Guid modelId,
        Guid jobId,
        string computeSize,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ParallelModelResponse response = await _client.GetAsync(
            endpoint: JobEndpoint(modelId, jobId, "log"),
            headers: CreateHeaders(computeSize),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParallelModelFeatureSelectionLogResponseModel.FromJson(response.Text);
    }

    public async Task<ParallelModelFeatureSelectionResultResponseModel> ResultAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    string inputEncryptionKey,
    string eventType = "feature_selection_blob_uploaded",
    string fileName = "result.json",
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
    {
        ParallelModelResponse response = await _client.GetAsync(
            endpoint: JobEndpoint(modelId, jobId, "result"),
            query: new Dictionary<string, string?>
            {
                ["eventType"] = RequireText(eventType, nameof(eventType)),
                ["fileName"] = RequireText(fileName, nameof(fileName))
            },
            headers: CreateHeaders(
                computeSize,
                inputEncryptionKey: inputEncryptionKey),
            timeout: timeout,
            cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        return ParallelModelFeatureSelectionResultResponseModel
            .FromJson(response.Text);
    }

    public async Task<ParallelModelFeatureSelectionExtractResponseModel> ExtractAsync(
        Guid modelId,
        Guid jobId,
        string fileName,
        string computeSize,
        string inputEncryptionKey,
        string outputEncryptionKey,
        string eventType = "feature_selection_blob_uploaded",
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ParallelModelResponse response = await _client.PostAsync(
            endpoint: JobEndpoint(modelId, jobId, "artifact/extract"),
            query: new Dictionary<string, string?>
            {
                ["eventType"] = RequireText(eventType, nameof(eventType)),
                ["fileName"] = RequireText(fileName, nameof(fileName))
            },
            headers: CreateHeaders(computeSize,
                inputEncryptionKey: inputEncryptionKey,
                outputEncryptionKey: outputEncryptionKey),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParallelModelFeatureSelectionExtractResponseModel.FromJson(response.Text);
    }

    public async Task<byte[]> DownloadBytesAsync(
        Guid modelId,
        Guid jobId,
        Guid blobId,
        string computeSize,
        string inputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        RequireId(blobId, nameof(blobId));
        string endpoint = JobEndpoint(modelId, jobId, $"artifact/{blobId:D}/download");
        Dictionary<string, string> headers = CreateHeaders(computeSize, inputEncryptionKey: inputEncryptionKey);
        headers["Accept"] = "*/*";
        using CancellationTokenSource timeoutSource = _client.CreateTimeoutToken(timeout, cancellationToken);
        using HttpResponseMessage response = await _client.SendCoreAsync(
            HttpMethod.Get, endpoint, null, null, headers, timeoutSource.Token)
            .ConfigureAwait(false);
        try
        {
            return await response.Content.ReadAsByteArrayAsync(timeoutSource.Token)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new ParallelModelTransportException("FeatureSelection artifact download was interrupted.", ex);
        }
    }

    private static string ModelEndpoint(Guid modelId)
    {
        RequireId(modelId, nameof(modelId));
        return $"api/v1/ml/model/{modelId:D}/feature-selection/job";
    }

    private static string JobEndpoint(Guid modelId, Guid jobId, string operation)
    {
        RequireId(jobId, nameof(jobId));
        return $"{ModelEndpoint(modelId)}/{jobId:D}/{operation}";
    }

    private static void RequireId(Guid value, string name)
    {
        if (value == Guid.Empty)
            throw new ParallelModelConfigurationException($"{name} must be a non-empty UUID.");
    }

    private static string RequireText(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ParallelModelConfigurationException($"{name} must be non-empty.");
        return value;
    }

    private static Dictionary<string, string> CreateHeaders(
        string computeSize,
        string? inputEncryptionKey = null,
        string? outputEncryptionKey = null)
    {
        Dictionary<string, string> headers = new()
        {
            [ComputeSizeHeader] = RequireText(computeSize, nameof(computeSize)).Trim()
        };
        if (inputEncryptionKey is not null)
            headers[InputKeyHeader] = ValidateEncryptionKey(inputEncryptionKey, nameof(inputEncryptionKey));
        if (outputEncryptionKey is not null)
            headers[OutputKeyHeader] = ValidateEncryptionKey(outputEncryptionKey, nameof(outputEncryptionKey));
        return headers;
    }

    private static string ValidateEncryptionKey(string key, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ParallelModelConfigurationException($"{parameterName} must be a non-empty Base64 key.");
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(key);
        }
        catch (FormatException)
        {
            throw new ParallelModelConfigurationException($"{parameterName} must be valid Base64.");
        }
        if (bytes.Length != 32)
            throw new ParallelModelConfigurationException(
                $"{parameterName} must decode to exactly 32 bytes.");
        return key;
    }
}