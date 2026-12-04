using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Cluster.Models.Requests;
using ParallelModel.Sdk.ML.Cluster.Models.Responses;
using System.Text.Json;

namespace ParallelModel.Sdk.ML.Cluster;

/// <summary>Provides operations for submitting and managing ParallelModel cluster jobs and retrieving their outputs.</summary>
public sealed class ParallelModelClusterClient
{
    /// <summary>HTTP header name for the requested compute size.</summary>
    private const string ComputeSizeHeader = "X-ParallelModel-Compute-Size";
    /// <summary>HTTP header name for the first input encryption key.</summary>
    private const string InputKeyHeader = "X-ParallelModel-Encryption-Key-Input1";
    /// <summary>HTTP header name for the second input encryption key.</summary>
    private const string Input2KeyHeader = "X-ParallelModel-Encryption-Key-Input2";
    /// <summary>HTTP header name for the output encryption key.</summary>
    private const string OutputKeyHeader = "X-ParallelModel-Encryption-Key-Output1";
    /// <summary>Underlying ParallelModel client used to send requests.</summary>
    private readonly ParallelModelClient _client;

    /// <summary>Initializes a new instance of the ParallelModelClusterClient class.</summary>
    /// <param name="client">The underlying ParallelModel client.</param>
    /// <exception cref="ArgumentNullException">The client is null.</exception>
    internal ParallelModelClusterClient(ParallelModelClient client)
        => _client = client ?? throw new ArgumentNullException(nameof(client));

    /// <summary>Submits an AgglomerativeClustering job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits a DBSCAN job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits a HDBSCAN job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits an OPTICS job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits a SpectralClustering job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits an AffinityPropagation job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="testEncryptionKey">The Base64 encryption key for the test data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits a Birch job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="testEncryptionKey">The Base64 encryption key for the test data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits a BisectingKMeans job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="testEncryptionKey">The Base64 encryption key for the test data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits a KMeans job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="testEncryptionKey">The Base64 encryption key for the test data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits a MeanShift job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="testEncryptionKey">The Base64 encryption key for the test data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits a MiniBatchKMeans job for the specified model.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="testEncryptionKey">The Base64 encryption key for the test data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job submission response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits a cluster job and deserializes the submission response.</summary>
    /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
    /// <typeparam name="TResponse">The type of the response to deserialize.</typeparam>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the deserialized submission response.</returns>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Submits a cluster job and deserializes the submission response.</summary>
    /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
    /// <typeparam name="TResponse">The type of the response to deserialize.</typeparam>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The job submission request containing the input and output configuration.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="trainEncryptionKey">The Base64 encryption key for the training data.</param>
    /// <param name="testEncryptionKey">The Base64 encryption key for the test data.</param>
    /// <param name="outputEncryptionKey">The Base64 encryption key for the output data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the deserialized submission response.</returns>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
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

    /// <summary>Requests cancellation of the specified cluster job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the cancellation response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Retrieves the reported status of the specified cluster job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job status response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Retrieves logs for the specified cluster job.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the job log response.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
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

    /// <summary>Retrieves the result of the specified cluster job.</summary>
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

    /// <summary>Requests extraction of the specified file from a cluster job artifact.</summary>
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

    /// <summary>Downloads a cluster job output blob as a byte array.</summary>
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
    /// <param name="modelId">The model identifier.</param>
    /// <param name="jobId">The job identifier.</param>
    /// <param name="blobId">The identifier of the artifact blob to download.</param>
    /// <param name="destination">The caller-owned writable stream that receives the downloaded bytes.</param>
    /// <param name="computeSize">The compute size identifier sent with the request.</param>
    /// <param name="inputEncryptionKey">The Base64 encryption key for the input data or artifact.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous download operation.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required identifier, compute size or supplied encryption key is invalid.</exception>
    /// <exception cref="ArgumentNullException">The destination is null.</exception>
    /// <exception cref="ArgumentException">The destination stream is not writable.</exception>
    /// <exception cref="ParallelModelTransportException">The download is interrupted by an HTTP transport error.</exception>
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

    /// <summary>Parses the JSON response into the declared return type.</summary>
    /// <typeparam name="TResponse">The type of the response to deserialize.</typeparam>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The parsed response.</returns>
    private static TResponse ParseJson<TResponse>(string json)
        where TResponse : class
    {
        return JsonSerializer.Deserialize<TResponse>(json)
            ?? throw new JsonException("Cluster response cannot be null.");
    }

    /// <summary>Parses the JSON response into the declared return type.</summary>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The parsed response.</returns>
    private static JsonElement ParseJson(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    /// <summary>Constructs the model-scoped job endpoint.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <returns>The relative endpoint path.</returns>
    private static string ModelEndpoint(Guid modelId)
    {
        RequireId(modelId, nameof(modelId));
        return $"api/v1/ml/model/{modelId:D}/cluster/job";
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
    /// <param name="input2EncryptionKey">The Base64 encryption key for the second input, if supplied.</param>
    /// <returns>The request header dictionary.</returns>
    /// <exception cref="ParallelModelConfigurationException">The supplied configuration value is invalid.</exception>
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
