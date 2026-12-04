using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Dataset.Models;
using System.Text.Json;

namespace ParallelModel.Sdk.ML.Dataset;

/// <summary>Provides operations for submitting and managing ParallelModel dataset jobs and retrieving their outputs.</summary>
public sealed class ParallelModelDatasetClient
{
    /// <summary>HTTP header name for the requested compute size.</summary>
    private const string ComputeSizeHeader = "X-ParallelModel-Compute-Size";
    /// <summary>HTTP header name for the first input encryption key.</summary>
    private const string InputKeyHeader = "X-ParallelModel-Encryption-Key-Input1";
    /// <summary>HTTP header name for the output encryption key.</summary>
    private const string OutputKeyHeader = "X-ParallelModel-Encryption-Key-Output1";
    /// <summary>Underlying ParallelModel client used to send requests.</summary>
    private readonly ParallelModelClient _client;
    /// <summary>Initializes a new instance of the ParallelModelDatasetClient class.</summary>
    /// <param name="client">The underlying ParallelModel client.</param>
    /// <exception cref="ArgumentNullException">The client is null.</exception>
    internal ParallelModelDatasetClient(ParallelModelClient client)
        => _client = client ?? throw new ArgumentNullException(nameof(client));

    /// <summary>Submits a dataset job for the specified model.</summary>
    /// <typeparam name="TAlgorithmParams">The type of the dataset algorithm parameters.</typeparam>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Requests cancellation of the specified dataset job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the cancellation response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Retrieves the reported status of the specified dataset job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job status response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Retrieves logs for the specified dataset job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job log response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Retrieves the result of the specified dataset job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="inputEncryptionKey">The Base64 encryption key for the input data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job result.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Requests extraction of the specified file from a dataset job artifact.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="filePath">The path of the file to extract from the dataset artifact.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="inputEncryptionKey">The Base64 encryption key for the input data or artifact.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the extraction response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Downloads a dataset job output blob as a byte array.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="datasetBlobId">The identifier of the dataset blob to download.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="inputEncryptionKey">The Base64 encryption key for the input data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the downloaded bytes.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ParallelModelTransportException">The download is interrupted by an HTTP transport error.</exception>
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

    /// <summary>Decodes the dataset submission response, including supported response wrappers.</summary>
    /// <typeparam name="TAlgorithmParams">The type of the dataset algorithm parameters.</typeparam>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The deserialized dataset submission response.</returns>
    /// <exception cref="ParallelModelResponseDecodeException">The submission response cannot be decoded.</exception>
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

    /// <summary>Constructs the model-scoped job endpoint.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <returns>The relative endpoint path.</returns>
    private static string ModelEndpoint(Guid modelId)
    {
        RequireId(modelId, nameof(modelId));
        return $"api/v1/ml/model/{modelId:D}/dataset/job";
    }

    /// <summary>Constructs the endpoint for an operation on a specified job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="operation">The operation segment of the job endpoint.</param>
    /// <returns>The relative job operation endpoint path.</returns>
    private static string JobEndpoint(Guid modelId, Guid jobId, string operation)
    {
        RequireId(jobId, nameof(jobId));
        return $"{ModelEndpoint(modelId)}/{jobId:D}/{operation}";
    }

    /// <summary>Constructs the dataset blob download endpoint.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="datasetBlobId">The identifier of the dataset blob to download.</param>
    /// <returns>The relative download endpoint path.</returns>
    private static string DownloadEndpoint(Guid modelId, Guid jobId, Guid datasetBlobId)
    {
        RequireId(datasetBlobId, nameof(datasetBlobId));
        return JobEndpoint(modelId, jobId, $"dataset/{datasetBlobId:D}/download");
    }

    /// <summary>Checks that the supplied identifier is not empty.</summary>
    /// <param name="value">The identifier to validate.</param>
    /// <param name="name">The name of the parameter being validated.</param>
    /// <exception cref="ParallelModelConfigurationException">The supplied configuration value is invalid.</exception>
    private static void RequireId(Guid value, string name)
    {
        if (value == Guid.Empty)
            throw new ParallelModelConfigurationException($"{name} must be a non-empty UUID.");
    }

    /// <summary>Constructs request headers for the compute size and supplied encryption keys.</summary>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="inputEncryptionKey">The Base64 encryption key for the input data or artifact.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <returns>The request header dictionary.</returns>
    /// <exception cref="ParallelModelConfigurationException">The supplied configuration value is invalid.</exception>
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

    /// <summary>Checks that the supplied key is valid Base64 and decodes to exactly 32 bytes.</summary>
    /// <param name="key">The Base64-encoded encryption key to validate.</param>
    /// <param name="parameterName">The name of the encryption key parameter.</param>
    /// <returns>The original validated encryption key.</returns>
    /// <exception cref="ParallelModelConfigurationException">The supplied configuration value is invalid.</exception>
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