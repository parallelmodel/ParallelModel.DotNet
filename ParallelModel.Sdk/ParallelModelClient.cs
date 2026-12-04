using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Cluster;
using ParallelModel.Sdk.ML.Dataset;
using ParallelModel.Sdk.ML.Decomposition;
using ParallelModel.Sdk.ML.Ensemble;
using ParallelModel.Sdk.ML.FeatureExtraction;
using ParallelModel.Sdk.ML.FeatureSelection;
using ParallelModel.Sdk.ML.GaussianProcess;
using ParallelModel.Sdk.ML.Impute;
using ParallelModel.Sdk.ML.Isotonic;
using ParallelModel.Sdk.ML.KernelRidge;
using ParallelModel.Sdk.ML.LinearModel;
using ParallelModel.Sdk.ML.ModelSelection;
using ParallelModel.Sdk.ML.NaiveBayes;
using ParallelModel.Sdk.ML.Neighbors;
using ParallelModel.Sdk.ML.NeuralNetwork;
using ParallelModel.Sdk.ML.Pipeline;
using ParallelModel.Sdk.ML.Predict;
using ParallelModel.Sdk.ML.Preprocessing;
using ParallelModel.Sdk.ML.RandomProjection;
using ParallelModel.Sdk.ML.Svm;
using ParallelModel.Sdk.ML.Tree;
using ParallelModel.Sdk.Shared.Blob;
using ParallelModel.Sdk.Shared.Model;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk
{
    /// <summary>
    /// Provides the main entry point for the ParallelModel SDK, including authentication, API requests, shared resources, machine learning operations and pipeline orchestration.
    /// </summary>
    /// <remarks>
    /// An internally created HTTP client is disposed with this instance. An externally supplied HTTP client remains owned by the caller.
    /// </remarks>
    public sealed class ParallelModelClient : IDisposable
    {
        /// <summary>
        /// Stores the validated copy of the authentication and API configuration.
        /// </summary>
        private readonly DefaultParallelModelAuthenticationOptions _defaultParallelModelAuthenticationOptions;
        /// <summary>
        /// Stores the HTTP client used for authentication and API communication.
        /// </summary>
        private readonly HttpClient _httpClient;
        /// <summary>
        /// Indicates whether this instance created the HTTP client and is responsible for disposing it.
        /// </summary>
        private readonly bool _ownsHttpClient;
        /// <summary>
        /// Gets the configured ParallelModel region sent with API requests.
        /// </summary>
        public string Region => _defaultParallelModelAuthenticationOptions.Region;
        /// <summary>
        /// Gets the authentication component used to obtain and refresh access tokens.
        /// </summary>
        public DefaultParallelModelAuthentication defaultParallelModelAuthentication
        {
            get;
        }
        /// <summary>
        /// Gets the client for managing ParallelModel model resources.
        /// </summary>
        public ParallelModelModelClient ModelClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for managing blob storage resources.
        /// </summary>
        public ParallelModelBlobClient BlobClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for generating and managing datasets.
        /// </summary>
        public ParallelModelDatasetClient DatasetClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for dataset splitting, cross-validation and model selection.
        /// </summary>
        public ParallelModelModelSelectionClient ModelSelectionClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for handling missing values through imputation.
        /// </summary>
        public ParallelModelImputeClient ImputeClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for preprocessing datasets.
        /// </summary>
        public ParallelModelPreprocessingClient PreprocessingClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for extracting features from input data.
        /// </summary>
        public ParallelModelFeatureExtractionClient FeatureExtractionClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for selecting relevant input features.
        /// </summary>
        public ParallelModelFeatureSelectionClient FeatureSelectionClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for support vector machine operations.
        /// </summary>
        public ParallelModelSvmClient SvmClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for decision tree and extra-tree operations.
        /// </summary>
        public ParallelModelTreeClient TreeClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for nearest-neighbor operations.
        /// </summary>
        public ParallelModelNeighborsClient NeighborsClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for clustering operations.
        /// </summary>
        public ParallelModelClusterClient ClusterClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for decomposition and dimensionality reduction.
        /// </summary>
        public ParallelModelDecompositionClient DecompositionClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for ensemble learning operations.
        /// </summary>
        public ParallelModelEnsembleClient EnsembleClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for Gaussian process operations.
        /// </summary>
        public ParallelModelGaussianProcessClient GaussianProcessClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for isotonic regression operations.
        /// </summary>
        public ParallelModelIsotonicClient IsotonicClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for kernel ridge regression operations.
        /// </summary>
        public ParallelModelKernelRidgeClient KernelRidgeClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for linear model operations.
        /// </summary>
        public ParallelModelLinearModelClient LinearModelClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for naive Bayes operations.
        /// </summary>
        public ParallelModelNaiveBayesClient NaiveBayesClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for neural network operations.
        /// </summary>
        public ParallelModelNeuralNetworkClient NeuralNetworkClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for random projection operations.
        /// </summary>
        public ParallelModelRandomProjectionClient RandomProjectionClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for running inference with trained models.
        /// </summary>
        public ParallelModelPredictClient PredictClient
        {
            get;
        }
        /// <summary>
        /// Gets the client for constructing and running machine learning pipelines.
        /// </summary>
        public ParallelModelPipelineClient PipelineClient
        {
            get;
        }
        /// <summary>
        /// Initializes the ParallelModel SDK client, validates a copy of the supplied configuration and creates the specialized resource and machine learning clients.
        /// </summary>
        /// <param name="defaultParallelModelAuthenticationOptions">The authentication settings, API base URIs, region and request configuration.</param>
        /// <param name="httpClient">An optional externally managed HTTP client. If omitted, a new HTTP client is created and owned by this instance.</param>
        /// <param name="timeProvider">An optional time provider for authentication; the system time provider is used when omitted.</param>
        /// <exception cref="ArgumentNullException">The authentication options are null.</exception>
        public ParallelModelClient(
            DefaultParallelModelAuthenticationOptions defaultParallelModelAuthenticationOptions,
            HttpClient? httpClient = null,
            TimeProvider? timeProvider = null)
        {
            ArgumentNullException.ThrowIfNull(defaultParallelModelAuthenticationOptions);
            _defaultParallelModelAuthenticationOptions = new DefaultParallelModelAuthenticationOptions
            {
                Region = defaultParallelModelAuthenticationOptions.Region,
                ClientId = defaultParallelModelAuthenticationOptions.ClientId,
                ClientSecret = defaultParallelModelAuthenticationOptions.ClientSecret,
                AuthBaseUri = defaultParallelModelAuthenticationOptions.AuthBaseUri,
                CoreBaseUri = defaultParallelModelAuthenticationOptions.CoreBaseUri,
                Timeout = defaultParallelModelAuthenticationOptions.Timeout,
                MaxRetries = defaultParallelModelAuthenticationOptions.MaxRetries,
                AutoRefreshToken = defaultParallelModelAuthenticationOptions.AutoRefreshToken,
                RetryOnUnauthorized = defaultParallelModelAuthenticationOptions.RetryOnUnauthorized,
                RefreshBeforeExpiry = defaultParallelModelAuthenticationOptions.RefreshBeforeExpiry
            };
            _defaultParallelModelAuthenticationOptions.Validate();
            _httpClient = httpClient ?? new HttpClient();
            _ownsHttpClient = httpClient is null;
            defaultParallelModelAuthentication = new DefaultParallelModelAuthentication(
                _defaultParallelModelAuthenticationOptions,
                _httpClient,
                timeProvider ?? TimeProvider.System);
            ModelClient = new ParallelModelModelClient(this);
            BlobClient = new ParallelModelBlobClient(this);
            DatasetClient = new ParallelModelDatasetClient(this);
            ModelSelectionClient = new ParallelModelModelSelectionClient(this);
            ImputeClient = new ParallelModelImputeClient(this);
            PreprocessingClient = new ParallelModelPreprocessingClient(this);
            FeatureExtractionClient = new ParallelModelFeatureExtractionClient(this);
            FeatureSelectionClient = new ParallelModelFeatureSelectionClient(this);
            SvmClient = new ParallelModelSvmClient(this);
            TreeClient = new ParallelModelTreeClient(this);
            NeighborsClient = new ParallelModelNeighborsClient(this);
            KernelRidgeClient = new ParallelModelKernelRidgeClient(this);
            LinearModelClient = new ParallelModelLinearModelClient(this);
            NaiveBayesClient = new ParallelModelNaiveBayesClient(this);
            NeuralNetworkClient = new ParallelModelNeuralNetworkClient(this);
            RandomProjectionClient = new ParallelModelRandomProjectionClient(this);
            ClusterClient = new ParallelModelClusterClient(this);
            DecompositionClient = new ParallelModelDecompositionClient(this);
            EnsembleClient = new ParallelModelEnsembleClient(this);
            GaussianProcessClient = new ParallelModelGaussianProcessClient(this);
            IsotonicClient = new ParallelModelIsotonicClient(this);
            PredictClient = new ParallelModelPredictClient(this);
            PipelineClient = new ParallelModelPipelineClient(this);
        }

        /// <summary>
        /// Authenticates with ParallelModel through the configured authentication component.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <returns>A task that returns the access token.</returns>
        public Task<string> AuthenticateAsync(
            CancellationToken cancellationToken = default)
            => defaultParallelModelAuthentication.AuthenticateAsync(cancellationToken);

        /// <summary>
        /// Sends an authenticated HTTP GET request to the Core API.
        /// </summary>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="headers">Optional request headers. Authorization and X-ParallelModel-Region are managed by the client.</param>
        /// <param name="timeout">The optional request timeout; when omitted, the configured timeout is used.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.</returns>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is not a safe relative API path.</exception>
        /// <exception cref="ParallelModelTransportException">The HTTP transport fails or the response body cannot be read.</exception>
        /// <exception cref="ParallelModelResponseDecodeException">The API returns malformed JSON with a JSON content type.</exception>
        public Task<ParallelModelResponse> GetAsync(
            string endpoint,
            IReadOnlyDictionary<string, string?>? query = null,
            IReadOnlyDictionary<string, string>? headers = null,
            TimeSpan? timeout = null,
            CancellationToken cancellationToken = default)
            => SendAsync(
                HttpMethod.Get,
                endpoint,
                null,
                query,
                headers,
                timeout,
                cancellationToken);

        /// <summary>
        /// Sends an authenticated HTTP POST request to the Core API with an optional JSON payload.
        /// </summary>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="jsonPayload">The optional request payload to serialize as JSON.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="headers">Optional request headers. Authorization and X-ParallelModel-Region are managed by the client.</param>
        /// <param name="timeout">The optional request timeout; when omitted, the configured timeout is used.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.</returns>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is not a safe relative API path.</exception>
        /// <exception cref="ParallelModelTransportException">The HTTP transport fails or the response body cannot be read.</exception>
        /// <exception cref="ParallelModelResponseDecodeException">The API returns malformed JSON with a JSON content type.</exception>
        public Task<ParallelModelResponse> PostAsync(
            string endpoint,
            object? jsonPayload = null,
            IReadOnlyDictionary<string, string?>? query = null,
            IReadOnlyDictionary<string, string>? headers = null,
            TimeSpan? timeout = null,
            CancellationToken cancellationToken = default)
            => SendAsync(
                HttpMethod.Post,
                endpoint,
                jsonPayload,
                query,
                headers,
                timeout,
                cancellationToken);

        /// <summary>
        /// Sends an authenticated HTTP PUT request to the Core API with an optional JSON payload.
        /// </summary>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="jsonPayload">The optional request payload to serialize as JSON.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="headers">Optional request headers. Authorization and X-ParallelModel-Region are managed by the client.</param>
        /// <param name="timeout">The optional request timeout; when omitted, the configured timeout is used.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.</returns>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is not a safe relative API path.</exception>
        /// <exception cref="ParallelModelTransportException">The HTTP transport fails or the response body cannot be read.</exception>
        /// <exception cref="ParallelModelResponseDecodeException">The API returns malformed JSON with a JSON content type.</exception>
        public Task<ParallelModelResponse> PutAsync(
            string endpoint,
            object? jsonPayload = null,
            IReadOnlyDictionary<string, string?>? query = null,
            IReadOnlyDictionary<string, string>? headers = null,
            TimeSpan? timeout = null,
            CancellationToken cancellationToken = default)
            => SendAsync(
                HttpMethod.Put,
                endpoint,
                jsonPayload,
                query,
                headers,
                timeout,
                cancellationToken);

        /// <summary>
        /// Sends an authenticated HTTP DELETE request to the Core API with an optional JSON payload.
        /// </summary>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="jsonPayload">The optional request payload to serialize as JSON.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="headers">Optional request headers. Authorization and X-ParallelModel-Region are managed by the client.</param>
        /// <param name="timeout">The optional request timeout; when omitted, the configured timeout is used.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.</returns>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is not a safe relative API path.</exception>
        /// <exception cref="ParallelModelTransportException">The HTTP transport fails or the response body cannot be read.</exception>
        /// <exception cref="ParallelModelResponseDecodeException">The API returns malformed JSON with a JSON content type.</exception>
        public Task<ParallelModelResponse> DeleteAsync(
            string endpoint,
            object? jsonPayload = null,
            IReadOnlyDictionary<string, string?>? query = null,
            IReadOnlyDictionary<string, string>? headers = null,
            TimeSpan? timeout = null,
            CancellationToken cancellationToken = default)
            => SendAsync(
                HttpMethod.Delete,
                endpoint,
                jsonPayload,
                query,
                headers,
                timeout,
                cancellationToken);

        /// <summary>
        /// Sends an authenticated request to the Core API, serializing the supplied payload as JSON when present.
        /// </summary>
        /// <param name="method">The HTTP method to use for the request.</param>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="jsonPayload">The optional request payload to serialize as JSON.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="headers">Optional request headers. Authorization and X-ParallelModel-Region are managed by the client.</param>
        /// <param name="timeout">The optional request timeout; when omitted, the configured timeout is used.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.</returns>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is not a safe relative API path.</exception>
        /// <exception cref="ParallelModelTransportException">The HTTP transport fails or the response body cannot be read.</exception>
        /// <exception cref="ParallelModelResponseDecodeException">The API returns malformed JSON with a JSON content type.</exception>
        public Task<ParallelModelResponse> SendAsync(
            HttpMethod method,
            string endpoint,
            object? jsonPayload = null,
            IReadOnlyDictionary<string, string?>? query = null,
            IReadOnlyDictionary<string, string>? headers = null,
            TimeSpan? timeout = null,
            CancellationToken cancellationToken = default)
        {
            string? json = jsonPayload is null ? null : JsonSerializer.Serialize(jsonPayload);
            Func<HttpContent?>? contentFactory = json is null
                ? null : () => new StringContent(json, Encoding.UTF8, "application/json");
            return SendContentAsync(
                method,
                endpoint,
                contentFactory,
                query,
                headers,
                timeout,
                cancellationToken);
        }

        /// <summary>
        /// Sends an authenticated request with caller-provided HTTP content to the Core API.
        /// </summary>
        /// <param name="method">The HTTP method to use for the request.</param>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="contentFactory">A factory that creates fresh HTTP content for each request attempt, or null when no content is required.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="headers">Optional request headers. Authorization and X-ParallelModel-Region are managed by the client.</param>
        /// <param name="timeout">The optional request timeout; when omitted, the configured timeout is used.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.</returns>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is not a safe relative API path.</exception>
        /// <exception cref="ParallelModelTransportException">The HTTP transport fails or the response body cannot be read.</exception>
        /// <exception cref="ParallelModelResponseDecodeException">The API returns malformed JSON with a JSON content type.</exception>
        /// <remarks>
        /// The content factory is invoked for each request attempt; it must provide fresh content if the request is retried.
        /// </remarks>
        public Task<ParallelModelResponse> SendContentAsync(
            HttpMethod method,
            string endpoint,
            Func<HttpContent?>? contentFactory,
            IReadOnlyDictionary<string, string?>? query = null,
            IReadOnlyDictionary<string, string>? headers = null,
            TimeSpan? timeout = null,
            CancellationToken cancellationToken = default)
            => SendApiContentAsync(method, endpoint, contentFactory, query, headers, timeout,
                cancellationToken, _defaultParallelModelAuthenticationOptions.CoreBaseUri, "Core");

        /// <summary>
        /// Sends an authenticated request with an optional JSON payload to the Auth API rather than the Core API.
        /// </summary>
        /// <param name="method">The HTTP method to use for the request.</param>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="jsonPayload">The optional request payload to serialize as JSON.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="timeout">The optional request timeout; when omitted, the configured timeout is used.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.</returns>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is not a safe relative API path.</exception>
        /// <exception cref="ParallelModelTransportException">The HTTP transport fails or the response body cannot be read.</exception>
        /// <exception cref="ParallelModelResponseDecodeException">The API returns malformed JSON with a JSON content type.</exception>
        internal Task<ParallelModelResponse> SendAuthApiAsync(
            HttpMethod method,
            string endpoint,
            object? jsonPayload = null,
            IReadOnlyDictionary<string, string?>? query = null,
            TimeSpan? timeout = null,
            CancellationToken cancellationToken = default)
        {
            string? json = jsonPayload is null ? null : JsonSerializer.Serialize(jsonPayload);
            Func<HttpContent?>? contentFactory = json is null
                ? null : () => new StringContent(json, Encoding.UTF8, "application/json");
            return SendApiContentAsync(method, endpoint, contentFactory, query, null, timeout,
                cancellationToken, _defaultParallelModelAuthenticationOptions.AuthBaseUri, "Auth");
        }

        /// <summary>
        /// Sends a request with a linked timeout token, reads the response body, parses available JSON and collects response and content headers.
        /// </summary>
        /// <param name="method">The HTTP method to use for the request.</param>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="contentFactory">A factory that creates fresh HTTP content for each request attempt, or null when no content is required.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="headers">Optional request headers. Authorization and X-ParallelModel-Region are managed by the client.</param>
        /// <param name="timeout">The optional request timeout; when omitted, the configured timeout is used.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <param name="baseUri">The base URI of the target API.</param>
        /// <param name="apiName">The target API name used in diagnostics and error messages.</param>
        /// <returns>A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.</returns>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is not a safe relative API path.</exception>
        /// <exception cref="ParallelModelTransportException">The HTTP transport fails or the response body cannot be read.</exception>
        /// <exception cref="ParallelModelResponseDecodeException">The API returns malformed JSON with a JSON content type.</exception>
        private async Task<ParallelModelResponse> SendApiContentAsync(
            HttpMethod method,
            string endpoint,
            Func<HttpContent?>? contentFactory,
            IReadOnlyDictionary<string, string?>? query,
            IReadOnlyDictionary<string, string>? headers,
            TimeSpan? timeout,
            CancellationToken cancellationToken,
            Uri baseUri,
            string apiName)
        {
            using CancellationTokenSource cancellationTokenSource = CreateTimeoutToken(timeout, cancellationToken);
            using HttpResponseMessage httpResponseMessageResponse = await SendApiAsync(
                method,
                endpoint,
                contentFactory,
                query,
                headers,
                cancellationTokenSource.Token,
                baseUri,
                apiName)
                .ConfigureAwait(false);
            string body;
            try
            {
                body = await httpResponseMessageResponse.Content
                    .ReadAsStringAsync(cancellationTokenSource.Token)
                    .ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                throw new ParallelModelTransportException($"Unable to read {apiName} API response.", ex);
            }
            JsonElement? bodyJsonElement = null;
            if (!string.IsNullOrEmpty(body))
            {
                try
                {
                    using JsonDocument bodyJsonDocument = JsonDocument.Parse(body);
                    bodyJsonElement = bodyJsonDocument.RootElement.Clone();
                }
                catch (JsonException ex)
                {
                    if (httpResponseMessageResponse.Content.Headers.ContentType?.MediaType?
                        .Contains("json", StringComparison.OrdinalIgnoreCase) == true)
                        throw new ParallelModelResponseDecodeException($"{apiName} API returned malformed JSON.", ex);
                }
            }
            Dictionary<string, string> responseHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, IEnumerable<string>> pair in httpResponseMessageResponse.Headers)
                responseHeaders[pair.Key] = string.Join(", ", pair.Value);
            foreach (KeyValuePair<string, IEnumerable<string>> pair in httpResponseMessageResponse.Content.Headers)
                responseHeaders[pair.Key] = string.Join(", ", pair.Value);
            return new ParallelModelResponse(
                StatusCode: httpResponseMessageResponse.StatusCode,
                Data: bodyJsonElement,
                Text: body,
                Headers: responseHeaders);
        }

        /// <summary>
        /// Creates a linked cancellation token source that also cancels after the validated request timeout.
        /// </summary>
        /// <param name="timeout">The optional request timeout; when omitted, the configured timeout is used.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <returns>The linked cancellation token source, which the caller is responsible for disposing.</returns>
        internal CancellationTokenSource CreateTimeoutToken(
            TimeSpan? timeout,
            CancellationToken cancellationToken)
        {
            TimeSpan timeSpan = timeout ?? _defaultParallelModelAuthenticationOptions.Timeout;
            DefaultParallelModelAuthenticationOptions.ValidateTimeout(timeSpan);
            CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cancellationTokenSource.CancelAfter(timeSpan);
            return cancellationTokenSource;
        }

        /// <summary>
        /// Sends an authenticated request to the Core API and returns the HTTP response without buffering its body.
        /// </summary>
        /// <param name="method">The HTTP method to use for the request.</param>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="contentFactory">A factory that creates fresh HTTP content for each request attempt, or null when no content is required.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="headers">Optional request headers. Authorization and X-ParallelModel-Region are managed by the client.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <returns>A task that returns the successful HTTP response message. The caller is responsible for disposing it.</returns>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is not a safe relative API path.</exception>
        /// <exception cref="ParallelModelTransportException">The HTTP transport fails or the response body cannot be read.</exception>
        internal Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string endpoint,
            Func<HttpContent?>? contentFactory,
            IReadOnlyDictionary<string, string?>? query,
            IReadOnlyDictionary<string, string>? headers,
            CancellationToken cancellationToken)
            => SendApiAsync(method, endpoint, contentFactory, query, headers, cancellationToken,
                _defaultParallelModelAuthenticationOptions.CoreBaseUri, "Core");

        /// <summary>
        /// Builds and sends an authenticated HTTP request, applies the configured region and optionally refreshes the token and retries once after an unauthorized response.
        /// </summary>
        /// <param name="method">The HTTP method to use for the request.</param>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="contentFactory">A factory that creates fresh HTTP content for each request attempt, or null when no content is required.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="headers">Optional request headers. Authorization and X-ParallelModel-Region are managed by the client.</param>
        /// <param name="cancellationToken">The cancellation token used to cancel the operation.</param>
        /// <param name="baseUri">The base URI of the target API.</param>
        /// <param name="apiName">The target API name used in diagnostics and error messages.</param>
        /// <returns>A task that returns the successful HTTP response message. The caller is responsible for disposing it.</returns>
        /// <exception cref="ArgumentNullException">The HTTP method is null.</exception>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is not a safe relative API path.</exception>
        /// <exception cref="ParallelModelTransportException">The HTTP request fails at the transport layer.</exception>
        /// <exception cref="InvalidOperationException">The retry loop reaches an unexpected terminal state.</exception>
        /// <remarks>
        /// Caller-supplied authorization and region headers are ignored. Non-successful responses are converted into SDK errors and disposed.
        /// </remarks>
        private async Task<HttpResponseMessage> SendApiAsync(
            HttpMethod method,
            string endpoint,
            Func<HttpContent?>? contentFactory,
            IReadOnlyDictionary<string, string?>? query,
            IReadOnlyDictionary<string, string>? headers,
            CancellationToken cancellationToken,
            Uri baseUri,
            string apiName)
        {
            ArgumentNullException.ThrowIfNull(method);
            Uri url = BuildApiUri(endpoint, query, baseUri, apiName);
            string token = await defaultParallelModelAuthentication.GetTokenAsync(cancellationToken).ConfigureAwait(false);
            int attempts = _defaultParallelModelAuthenticationOptions.RetryOnUnauthorized ? 2 : 1;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                using HttpRequestMessage httpRequestMessage = new HttpRequestMessage(method, url);
                httpRequestMessage.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                if (headers is not null && headers.Keys.Any(key => key.Equals("Accept", StringComparison.OrdinalIgnoreCase)))
                    httpRequestMessage.Headers.Accept.Clear();
                if (headers is not null)
                {
                    foreach (var header in headers)
                    {
                        if (header.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase) ||
                            header.Key.Equals("X-ParallelModel-Region", StringComparison.OrdinalIgnoreCase))
                            continue;
                        httpRequestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }
                httpRequestMessage.Headers.Remove("X-ParallelModel-Region");
                httpRequestMessage.Headers.TryAddWithoutValidation("X-ParallelModel-Region", Region);
                httpRequestMessage.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                httpRequestMessage.Content = contentFactory?.Invoke();
                HttpResponseMessage httpResponseMessage;
                try
                {
                    httpResponseMessage = await _httpClient.SendAsync(
                        httpRequestMessage,
                        HttpCompletionOption.ResponseHeadersRead,
                        cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (HttpRequestException ex)
                {
                    throw new ParallelModelTransportException($"{apiName} API HTTP transport failed.", ex);
                }
                if (httpResponseMessage.StatusCode == HttpStatusCode.Unauthorized &&
                    _defaultParallelModelAuthenticationOptions.RetryOnUnauthorized && attempt == 0)
                {
                    httpResponseMessage.Dispose();
                    token = await defaultParallelModelAuthentication
                        .RefreshIfRejectedAsync(token, cancellationToken)
                        .ConfigureAwait(false);
                    continue;
                }
                if (!httpResponseMessage.IsSuccessStatusCode)
                {
                    try
                    {
                        throw await ApiErrorFactory.FromResponseAsync(
                            httpResponseMessage,
                            $"ParallelModel {apiName} API request failed",
                            cancellationToken)
                            .ConfigureAwait(false);
                    }
                    finally { httpResponseMessage.Dispose(); }
                }
                return httpResponseMessage;
            }
            throw new InvalidOperationException($"Unreachable {apiName} API retry state.");
        }

        /// <summary>
        /// Constructs the API request URI from a safe relative endpoint and appends escaped query parameters while preserving any existing query string.
        /// </summary>
        /// <param name="endpoint">The relative endpoint path within the target API.</param>
        /// <param name="query">Optional query parameters to append to the request URI.</param>
        /// <param name="baseUri">The base URI of the target API.</param>
        /// <param name="apiName">The target API name used in diagnostics and error messages.</param>
        /// <returns>The resulting absolute request URI.</returns>
        /// <exception cref="ParallelModelConfigurationException">The endpoint is empty, absolute, contains a fragment or backslash, or contains a dot path segment.</exception>
        private static Uri BuildApiUri(string endpoint, IReadOnlyDictionary<string, string?>? query, Uri baseUri, string apiName)
        {
            if (string.IsNullOrWhiteSpace(endpoint) || endpoint.StartsWith("//", StringComparison.Ordinal) ||
                endpoint.Contains("://", StringComparison.Ordinal) || endpoint.Contains('\\') ||
                endpoint.Contains('#') || endpoint.Split('/', '?').Any(part => part == ".." || part == "."))
                throw new ParallelModelConfigurationException($"Endpoint must be a safe relative {apiName} API path.");
            string path = endpoint.TrimStart('/');
            Uri uri = new Uri($"{baseUri.AbsoluteUri.TrimEnd('/')}/{path}");
            if (query is null || query.Count == 0)
                return uri;
            UriBuilder uriBuilder = new UriBuilder(uri);
            IEnumerable<string> items = query.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value ?? "")}");
            string existing = uriBuilder.Query.TrimStart('?');
            uriBuilder.Query = string.Join("&", (string.IsNullOrEmpty(existing) ? Enumerable.Empty<string>() : new[] { existing }).Concat(items));
            return uriBuilder.Uri;
        }

        /// <summary>
        /// Disposes the HTTP client if it was created by this instance; externally supplied HTTP clients are left undisposed.
        /// </summary>
        public void Dispose()
        {
            if (_ownsHttpClient)
                _httpClient.Dispose();
        }
    }
}