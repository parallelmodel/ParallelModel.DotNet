using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.FeatureSelection.Models;
using ParallelModel.Sdk.ML.FeatureSelection.Models.Requests;

namespace ParallelModel.Sdk.ML.FeatureSelection;

/// <summary>Provides operations for submitting and managing ParallelModel feature selection jobs and retrieving their outputs.</summary>
public sealed class ParallelModelFeatureSelectionClient
{
    /// <summary>HTTP header name for the requested compute size.</summary>
    private const string ComputeSizeHeader = "X-ParallelModel-Compute-Size";
    /// <summary>HTTP header name for the first input encryption key.</summary>
    private const string InputKeyHeader = "X-ParallelModel-Encryption-Key-Input1";
    /// <summary>HTTP header name for the output encryption key.</summary>
    private const string OutputKeyHeader = "X-ParallelModel-Encryption-Key-Output1";
    /// <summary>Underlying ParallelModel client used to send requests.</summary>
    private readonly ParallelModelClient _client;

    /// <summary>Initializes a new instance of the ParallelModelFeatureSelectionClient class.</summary>
    /// <param name="client">The underlying ParallelModel client.</param>
    /// <exception cref="ArgumentNullException">The client is null.</exception>
    internal ParallelModelFeatureSelectionClient(ParallelModelClient client)
        => _client = client ?? throw new ArgumentNullException(nameof(client));

    /// <summary>Submits a feature selection job for the specified model.</summary>
    /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="inputEncryptionKey">The Base64 encryption key for the input data or artifact.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Requests cancellation of the specified feature selection job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the cancellation response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Retrieves the reported status of the specified feature selection job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job status response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Retrieves logs for the specified feature selection job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job log response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Retrieves the result of the specified feature selection job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="inputEncryptionKey">The Base64 encryption key for the input data or artifact.</param>
    /// <param name="eventType">The event type used to locate the generated artifact.</param>
    /// <param name="fileName">The name of the requested file in the artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job result.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Requests extraction of the specified file from a feature selection job artifact.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="fileName">The name of the requested file in the artifact.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="inputEncryptionKey">The Base64 encryption key for the input data or artifact.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="eventType">The event type used to locate the generated artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the extraction response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Downloads a feature selection job output blob as a byte array.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="blobId">The identifier of the artifact blob to download.</param>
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

    /// <summary>Constructs the model-scoped job endpoint.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <returns>The relative endpoint path.</returns>
    private static string ModelEndpoint(Guid modelId)
    {
        RequireId(modelId, nameof(modelId));
        return $"api/v1/ml/model/{modelId:D}/feature-selection/job";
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

    /// <summary>Checks that the supplied identifier is not empty.</summary>
    /// <param name="value">The identifier to validate.</param>
    /// <param name="name">The name of the parameter being validated.</param>
    /// <exception cref="ParallelModelConfigurationException">The supplied configuration value is invalid.</exception>
    private static void RequireId(Guid value, string name)
    {
        if (value == Guid.Empty)
            throw new ParallelModelConfigurationException($"{name} must be a non-empty UUID.");
    }

    /// <summary>Checks that the supplied text is not empty or whitespace.</summary>
    /// <param name="value">The text to validate.</param>
    /// <param name="name">The name of the parameter being validated.</param>
    /// <returns>The validated text.</returns>
    /// <exception cref="ParallelModelConfigurationException">The supplied configuration value is invalid.</exception>
    private static string RequireText(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ParallelModelConfigurationException($"{name} must be non-empty.");
        return value;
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