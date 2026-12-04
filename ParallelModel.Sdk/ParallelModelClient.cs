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
    public sealed class ParallelModelClient : IDisposable
    {
        private readonly DefaultParallelModelAuthenticationOptions _defaultParallelModelAuthenticationOptions;
        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;
        public string Region => _defaultParallelModelAuthenticationOptions.Region;
        public DefaultParallelModelAuthentication defaultParallelModelAuthentication
        {
            get;
        }
        public ParallelModelModelClient ModelClient
        {
            get;
        }
        public ParallelModelBlobClient BlobClient
        {
            get;
        }
        public ParallelModelDatasetClient DatasetClient
        {
            get;
        }
        public ParallelModelModelSelectionClient ModelSelectionClient
        {
            get;
        }
        public ParallelModelImputeClient ImputeClient
        {
            get;
        }
        public ParallelModelPreprocessingClient PreprocessingClient
        {
            get;
        }
        public ParallelModelFeatureExtractionClient FeatureExtractionClient
        {
            get;
        }
        public ParallelModelFeatureSelectionClient FeatureSelectionClient
        {
            get;
        }
        public ParallelModelSvmClient SvmClient
        {
            get;
        }
        public ParallelModelTreeClient TreeClient
        {
            get;
        }
        public ParallelModelNeighborsClient NeighborsClient
        {
            get;
        }
        public ParallelModelClusterClient ClusterClient
        {
            get;
        }
        public ParallelModelDecompositionClient DecompositionClient
        {
            get;
        }
        public ParallelModelEnsembleClient EnsembleClient
        {
            get;
        }
        public ParallelModelGaussianProcessClient GaussianProcessClient
        {
            get;
        }
        public ParallelModelIsotonicClient IsotonicClient
        {
            get;
        }
        public ParallelModelKernelRidgeClient KernelRidgeClient
        {
            get;
        }
        public ParallelModelLinearModelClient LinearModelClient
        {
            get;
        }
        public ParallelModelNaiveBayesClient NaiveBayesClient
        {
            get;
        }
        public ParallelModelNeuralNetworkClient NeuralNetworkClient
        {
            get;
        }
        public ParallelModelRandomProjectionClient RandomProjectionClient
        {
            get;
        }
        public ParallelModelPredictClient PredictClient
        {
            get;
        }
        public ParallelModelPipelineClient PipelineClient
        {
            get;
        }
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

        public Task<string> AuthenticateAsync(
            CancellationToken cancellationToken = default)
            => defaultParallelModelAuthentication.AuthenticateAsync(cancellationToken);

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

        internal Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string endpoint,
            Func<HttpContent?>? contentFactory,
            IReadOnlyDictionary<string, string?>? query,
            IReadOnlyDictionary<string, string>? headers,
            CancellationToken cancellationToken)
            => SendApiAsync(method, endpoint, contentFactory, query, headers, cancellationToken,
                _defaultParallelModelAuthenticationOptions.CoreBaseUri, "Core");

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

        public void Dispose()
        {
            if (_ownsHttpClient)
                _httpClient.Dispose();
        }
    }
}