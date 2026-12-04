using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Cluster.Models.Requests;
using ParallelModel.Sdk.ML.Cluster.Models.Responses;
using System.Text.Json;

namespace ParallelModel.Sdk.ML.Cluster;

public sealed class ParallelModelClusterClient
{
    private const string ComputeSizeHeader = "X-ParallelModel-Compute-Size";
    private const string InputKeyHeader = "X-ParallelModel-Encryption-Key-Input1";
    private const string Input2KeyHeader = "X-ParallelModel-Encryption-Key-Input2";
    private const string OutputKeyHeader = "X-ParallelModel-Encryption-Key-Output1";
    private readonly ParallelModelClient _client;

    internal ParallelModelClusterClient(ParallelModelClient client)
        => _client = client ?? throw new ArgumentNullException(nameof(client));

    public Task<AgglomerativeClusteringJobSendResponseModel> SendAsync(
        Guid modelId,
        AgglomerativeClusteringJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<AgglomerativeClusteringJobSendRequestModel, AgglomerativeClusteringJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    public Task<DBSCANJobSendResponseModel> SendAsync(
        Guid modelId,
        DBSCANJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<DBSCANJobSendRequestModel, DBSCANJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    public Task<HDBSCANJobSendResponseModel> SendAsync(
        Guid modelId,
        HDBSCANJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<HDBSCANJobSendRequestModel, HDBSCANJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    public Task<OPTICSJobSendResponseModel> SendAsync(
        Guid modelId,
        OPTICSJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<OPTICSJobSendRequestModel, OPTICSJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    public Task<SpectralClusteringJobSendResponseModel> SendAsync(
        Guid modelId,
        SpectralClusteringJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<SpectralClusteringJobSendRequestModel, SpectralClusteringJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    public Task<AffinityPropagationJobSendResponseModel> SendAsync(
        Guid modelId,
        AffinityPropagationJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string testEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<AffinityPropagationJobSendRequestModel, AffinityPropagationJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, testEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    public Task<BirchJobSendResponseModel> SendAsync(
        Guid modelId,
        BirchJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string testEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<BirchJobSendRequestModel, BirchJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, testEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    public Task<BisectingKMeansJobSendResponseModel> SendAsync(
        Guid modelId,
        BisectingKMeansJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string testEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<BisectingKMeansJobSendRequestModel, BisectingKMeansJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, testEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    public Task<KMeansJobSendResponseModel> SendAsync(
        Guid modelId,
        KMeansJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string testEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<KMeansJobSendRequestModel, KMeansJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, testEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    public Task<MeanShiftJobSendResponseModel> SendAsync(
        Guid modelId,
        MeanShiftJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string testEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<MeanShiftJobSendRequestModel, MeanShiftJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, testEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    public Task<MiniBatchKMeansJobSendResponseModel> SendAsync(
        Guid modelId,
        MiniBatchKMeansJobSendRequestModel request,
        string computeSize,
        string trainEncryptionKey,
        string testEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        => SendCoreAsync<MiniBatchKMeansJobSendRequestModel, MiniBatchKMeansJobSendResponseModel>(
            modelId, request, computeSize, trainEncryptionKey, testEncryptionKey, outputEncryptionKey, timeout, cancellationToken);

    private async Task<TResponse> SendCoreAsync<TRequest, TResponse>(
        Guid modelId,
        TRequest request,
        string computeSize,
        string trainEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        where TRequest : class, IParallelModelClusterSendRequest
        where TResponse : class
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request is not (AgglomerativeClusteringJobSendRequestModel or DBSCANJobSendRequestModel or HDBSCANJobSendRequestModel or OPTICSJobSendRequestModel or SpectralClusteringJobSendRequestModel))
            throw new ParallelModelConfigurationException("This overload requires a train-only Cluster request.");
        ParallelModelResponse parallelModelResponse = await _client.PostAsync(
            endpoint: ModelEndpoint(modelId) + "/send",
            jsonPayload: request,
            headers: CreateHeaders(computeSize,
                inputEncryptionKey: ValidateEncryptionKey(trainEncryptionKey, nameof(trainEncryptionKey)),
                outputEncryptionKey: ValidateEncryptionKey(outputEncryptionKey, nameof(outputEncryptionKey))),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParseJson<TResponse>(parallelModelResponse.Text);
    }

    private async Task<TResponse> SendCoreAsync<TRequest, TResponse>(
        Guid modelId,
        TRequest request,
        string computeSize,
        string trainEncryptionKey,
        string testEncryptionKey,
        string outputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        where TRequest : class, IParallelModelClusterSendRequest
        where TResponse : class
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request is not (AffinityPropagationJobSendRequestModel or BirchJobSendRequestModel or BisectingKMeansJobSendRequestModel or KMeansJobSendRequestModel or MeanShiftJobSendRequestModel or MiniBatchKMeansJobSendRequestModel))
            throw new ParallelModelConfigurationException("This overload requires a train-and-test Cluster request.");
        ParallelModelResponse parallelModelResponse = await _client.PostAsync(
            endpoint: ModelEndpoint(modelId) + "/send",
            jsonPayload: request,
            headers: CreateHeaders(computeSize,
                inputEncryptionKey: ValidateEncryptionKey(trainEncryptionKey, nameof(trainEncryptionKey)),
                input2EncryptionKey: ValidateEncryptionKey(testEncryptionKey, nameof(testEncryptionKey)),
                outputEncryptionKey: ValidateEncryptionKey(outputEncryptionKey, nameof(outputEncryptionKey))),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParseJson<TResponse>(parallelModelResponse.Text);
    }

    public async Task<JsonElement> CancelAsync(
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
        return ParseJson(parallelModelResponse.Text);
    }

    public async Task<ParallelModelClusterJobStatusResponseModel> StatusAsync(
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
        return ParseJson<ParallelModelClusterJobStatusResponseModel>(parallelModelResponse.Text);
    }

    public async Task<ParallelModelClusterJobLogResponseModel[]> LogAsync(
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
        return ParseJson<ParallelModelClusterJobLogResponseModel[]>(parallelModelResponse.Text);
    }

    public async Task<JsonElement> ResultAsync(
    Guid modelId,
    Guid jobId,
    string computeSize,
    string inputEncryptionKey,
    string eventType = "cluster_blob_uploaded",
    string fileName = "result.json",
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
    {
        ParallelModelResponse parallelModelResponse = await _client.GetAsync(
            endpoint: JobEndpoint(modelId, jobId, "result"),
            query: new Dictionary<string, string?>
            {
                ["eventType"] = RequireText(eventType, nameof(eventType)),
                ["fileName"] = RequireText(fileName, nameof(fileName))
            },
            headers: CreateHeaders(
                computeSize,
                inputEncryptionKey: ValidateEncryptionKey(inputEncryptionKey, nameof(inputEncryptionKey))),
            timeout: timeout,
            cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        return ParseJson(parallelModelResponse.Text);
    }

    public async Task<ParallelModelClusterJobExtractResponseModel> ExtractAsync(
        Guid modelId,
        Guid jobId,
        string fileName,
        string computeSize,
        string inputEncryptionKey,
        string outputEncryptionKey,
        string eventType = "cluster_blob_uploaded",
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ParallelModelResponse parallelModelResponse = await _client.PostAsync(
            endpoint: JobEndpoint(modelId, jobId, "artifact/extract"),
            query: new Dictionary<string, string?>
            {
                ["eventType"] = RequireText(eventType, nameof(eventType)),
                ["fileName"] = RequireText(fileName, nameof(fileName))
            },
            headers: CreateHeaders(computeSize,
                inputEncryptionKey: ValidateEncryptionKey(inputEncryptionKey, nameof(inputEncryptionKey)),
                outputEncryptionKey: ValidateEncryptionKey(outputEncryptionKey, nameof(outputEncryptionKey))),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParseJson<ParallelModelClusterJobExtractResponseModel>(parallelModelResponse.Text);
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
        Dictionary<string, string> headers = CreateHeaders(computeSize, inputEncryptionKey: ValidateEncryptionKey(inputEncryptionKey, nameof(inputEncryptionKey)));
        headers["Accept"] = "*/*";
        using CancellationTokenSource timeoutSource = _client.CreateTimeoutToken(timeout, cancellationToken);
        using HttpResponseMessage httpResponseMessage = await _client.SendCoreAsync(
            HttpMethod.Get, endpoint, null, null, headers, timeoutSource.Token)
            .ConfigureAwait(false);
        try
        {
            return await httpResponseMessage.Content.ReadAsByteArrayAsync(timeoutSource.Token)
                .ConfigureAwait(false);
        }
        catch (HttpRequestException httpRequestException)
        {
            throw new ParallelModelTransportException("Cluster artifact download was interrupted.", httpRequestException);
        }
    }

    /// <summary>Downloads an artifact into a caller-owned stream.</summary>
    public async Task DownloadToStreamAsync(
        Guid modelId,
        Guid jobId,
        Guid blobId,
        Stream destination,
        string computeSize,
        string inputEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        if (!destination.CanWrite)
            throw new ArgumentException("Destination stream must be writable.", nameof(destination));
        RequireId(blobId, nameof(blobId));
        string endpoint = JobEndpoint(modelId, jobId, $"artifact/{blobId:D}/download");
        Dictionary<string, string> headers = CreateHeaders(computeSize, inputEncryptionKey: ValidateEncryptionKey(inputEncryptionKey, nameof(inputEncryptionKey)));
        headers["Accept"] = "*/*";
        using CancellationTokenSource timeoutSource = _client.CreateTimeoutToken(timeout, cancellationToken);
        using HttpResponseMessage httpResponseMessage = await _client.SendCoreAsync(
            HttpMethod.Get, endpoint, null, null, headers, timeoutSource.Token)
            .ConfigureAwait(false);
        try
        {
            await httpResponseMessage.Content.CopyToAsync(destination, timeoutSource.Token).ConfigureAwait(false);
        }
        catch (HttpRequestException httpRequestException)
        {
            throw new ParallelModelTransportException("Cluster artifact download was interrupted.", httpRequestException);
        }
    }

    private static TResponse ParseJson<TResponse>(string json)
        where TResponse : class
    {
        return JsonSerializer.Deserialize<TResponse>(json)
            ?? throw new JsonException("Cluster response cannot be null.");
    }

    private static JsonElement ParseJson(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static string ModelEndpoint(Guid modelId)
    {
        RequireId(modelId, nameof(modelId));
        return $"api/v1/ml/model/{modelId:D}/cluster/job";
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
        string? outputEncryptionKey = null,
        string? input2EncryptionKey = null)
    {
        Dictionary<string, string> headers = new()
        {
            [ComputeSizeHeader] = RequireText(computeSize, nameof(computeSize)).Trim()
        };
        if (inputEncryptionKey is not null)
            headers[InputKeyHeader] = ValidateEncryptionKey(inputEncryptionKey, nameof(inputEncryptionKey));
        if (input2EncryptionKey is not null)
            headers[Input2KeyHeader] = ValidateEncryptionKey(input2EncryptionKey, nameof(input2EncryptionKey));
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
