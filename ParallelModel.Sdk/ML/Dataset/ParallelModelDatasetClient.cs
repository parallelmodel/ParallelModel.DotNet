using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Dataset.Models;
using System.Text.Json;

namespace ParallelModel.Sdk.ML.Dataset;

public sealed class ParallelModelDatasetClient
{
    private const string ComputeSizeHeader = "X-ParallelModel-Compute-Size";
    private const string InputKeyHeader = "X-ParallelModel-Encryption-Key-Input1";
    private const string OutputKeyHeader = "X-ParallelModel-Encryption-Key-Output1";
    private readonly ParallelModelClient _client;
    internal ParallelModelDatasetClient(ParallelModelClient client)
        => _client = client ?? throw new ArgumentNullException(nameof(client));

    public async Task<ParallelModelDatasetSendResponseModel<TAlgorithmParams>> SendAsync<TAlgorithmParams>(
        Guid modelId,
        ParallelModelDatasetSendRequestModel<TAlgorithmParams> request,
        string computeSize,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        where TAlgorithmParams : class
    {
        ArgumentNullException.ThrowIfNull(request);
        ParallelModelResponse parallelModelResponse = await _client.PostAsync(
            endpoint: ModelEndpoint(modelId) + "/send",
            jsonPayload: request,
            headers: CreateHeaders(computeSize, outputEncryptionKey: outputEncryptionKey),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return DeserializeSendResponse<TAlgorithmParams>(parallelModelResponse.Text);
    }

    public async Task<ParallelModelDatasetCancelResponseModel> CancelAsync(
        Guid modelId,
        Guid jobId,
        string computeSize,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ParallelModelResponse parallelModelResponse = await _client.PostAsync(
            endpoint: JobEndpoint(modelId, jobId, "cancel"),
            headers: CreateHeaders(computeSize),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParallelModelDatasetCancelResponseModel.FromJson(parallelModelResponse.Text);
    }

    public async Task<ParallelModelDatasetStatusResponseModel> StatusAsync(
        Guid modelId,
        Guid jobId,
        string computeSize,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ParallelModelResponse parallelModelResponse = await _client.GetAsync(
            endpoint: JobEndpoint(modelId, jobId, "status"),
            headers: CreateHeaders(computeSize),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParallelModelDatasetStatusResponseModel.FromJson(parallelModelResponse.Text);
    }

    public async Task<IReadOnlyList<ParallelModelDatasetLogResponseModel>> LogAsync(
        Guid modelId,
        Guid jobId,
        string computeSize,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ParallelModelResponse parallelModelResponse = await _client.GetAsync(
            endpoint: JobEndpoint(modelId, jobId, "log"),
            headers: CreateHeaders(computeSize),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParallelModelDatasetLogResponseModel.FromJson(parallelModelResponse.Text);
    }

    public async Task<ParallelModelDatasetResultResponseModel> ResultAsync(
        Guid modelId,
        Guid jobId,
        string computeSize,
        string inputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ParallelModelResponse parallelModelResponse = await _client.GetAsync(
            endpoint: JobEndpoint(modelId, jobId, "result"),
            headers: CreateHeaders(computeSize, inputEncryptionKey: inputEncryptionKey),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParallelModelDatasetResultResponseModel.FromJson(parallelModelResponse.Text);
    }

    public async Task<ParallelModelDatasetExtractResponseModel> ExtractAsync(
        Guid modelId,
        Guid jobId,
        string filePath,
        string computeSize,
        string inputEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ParallelModelConfigurationException(
                "filePath must be non-empty.");
        ParallelModelResponse parallelModelResponse = await _client.PostAsync(
            endpoint: JobEndpoint(modelId, jobId, "extract"),
            query: new Dictionary<string, string?>
            {
                ["filepath"] = filePath
            },
            headers: CreateHeaders(
                computeSize,
                inputEncryptionKey: inputEncryptionKey,
                outputEncryptionKey: outputEncryptionKey),
            timeout: timeout,
            cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        return ParallelModelDatasetExtractResponseModel.FromJson(parallelModelResponse.Text);
    }

    public async Task<byte[]> DownloadBytesAsync(
        Guid modelId,
        Guid jobId,
        Guid datasetBlobId,
        string computeSize,
        string inputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        string endpoint = DownloadEndpoint(modelId, jobId, datasetBlobId);
        Dictionary<string, string> headers = CreateHeaders(computeSize, inputEncryptionKey: inputEncryptionKey);
        headers["Accept"] = "*/*";
        CancellationTokenSource timeoutSource = _client.CreateTimeoutToken(timeout, cancellationToken);
        HttpResponseMessage response = await _client.SendCoreAsync(
            HttpMethod.Get, endpoint, null, null, headers, timeoutSource.Token)
            .ConfigureAwait(false);
        try
        {
            return await response.Content.ReadAsByteArrayAsync(timeoutSource.Token)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException ex)
        {
            throw new ParallelModelTransportException("Dataset download was interrupted.", ex);
        }
    }

    private static ParallelModelDatasetSendResponseModel<TAlgorithmParams>
        DeserializeSendResponse<TAlgorithmParams>(string json)
        where TAlgorithmParams : class
    {
        try
        {
            JsonDocument jsonDocument = JsonDocument.Parse(json);
            JsonElement payload = jsonDocument.RootElement;
            if (payload.ValueKind != JsonValueKind.Object)
                throw new JsonException("Dataset send response must be a JSON object.");
            if (payload.TryGetProperty("response", out JsonElement response) &&
                response.ValueKind == JsonValueKind.Object)
                payload = response;
            if (payload.TryGetProperty("data", out JsonElement data) &&
                data.ValueKind == JsonValueKind.Object)
                payload = data;
            if (!payload.TryGetProperty("job_id", out _) ||
                !payload.TryGetProperty("status", out _))
                throw new JsonException("Dataset send response is missing job_id or status.");
            return payload.Deserialize<ParallelModelDatasetSendResponseModel<TAlgorithmParams>>()
                ?? throw new JsonException("Dataset send response could not be deserialized.");
        }
        catch (JsonException ex)
        {
            throw new ParallelModelResponseDecodeException("Unable to decode dataset send response.", ex);
        }
    }

    private static string ModelEndpoint(Guid modelId)
    {
        RequireId(modelId, nameof(modelId));
        return $"api/v1/ml/model/{modelId:D}/dataset/job";
    }

    private static string JobEndpoint(Guid modelId, Guid jobId, string operation)
    {
        RequireId(jobId, nameof(jobId));
        return $"{ModelEndpoint(modelId)}/{jobId:D}/{operation}";
    }

    private static string DownloadEndpoint(Guid modelId, Guid jobId, Guid datasetBlobId)
    {
        RequireId(datasetBlobId, nameof(datasetBlobId));
        return JobEndpoint(modelId, jobId, $"dataset/{datasetBlobId:D}/download");
    }

    private static void RequireId(Guid value, string name)
    {
        if (value == Guid.Empty)
            throw new ParallelModelConfigurationException($"{name} must be a non-empty UUID.");
    }

    private static Dictionary<string, string> CreateHeaders(
        string computeSize,
        string? inputEncryptionKey = null,
        string? outputEncryptionKey = null)
    {
        if (string.IsNullOrWhiteSpace(computeSize))
            throw new ParallelModelConfigurationException("computeSize must be non-empty.");
        Dictionary<string, string> headers = new Dictionary<string, string>
        {
            [ComputeSizeHeader] = computeSize.Trim()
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