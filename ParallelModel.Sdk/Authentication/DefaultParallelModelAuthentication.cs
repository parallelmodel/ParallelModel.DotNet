using ParallelModel.Sdk.Authentication.Models.Authentication;
using ParallelModel.Sdk.Exceptions;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
namespace ParallelModel.Sdk.Authentication;

/// <summary>
/// Manages OAuth access tokens, scope discovery and authentication requests for the ParallelModel SDK.
/// </summary>
/// <remarks>
/// Caches access tokens and serializes token issuance and refresh operations to coordinate concurrent callers.
/// </remarks>
public sealed class DefaultParallelModelAuthentication
{
    /// <summary>
    /// The HTTP client used to send authentication requests.
    /// </summary>
    private readonly HttpClient _httpClient;
    /// <summary>
    /// The configuration used for authentication requests and token management.
    /// </summary>
    private readonly DefaultParallelModelAuthenticationOptions _defaultParallelModelAuthenticationOptions;
    /// <summary>
    /// The time provider used for token validity and retry calculations.
    /// </summary>
    private readonly TimeProvider _timeProvider;
    /// <summary>
    /// Serializes token issuance and refresh operations.
    /// </summary>
    private readonly SemaphoreSlim _semaphoreSlim = new SemaphoreSlim(1, 1);
    /// <summary>
    /// Represents a cached access token and its validity thresholds.
    /// </summary>
    /// <param name="Value">The access token value.</param>
    /// <param name="ExpiresAt">The effective expiration time, including the safety margin.</param>
    /// <param name="RefreshAt">The time at which proactive refresh becomes necessary.</param>
    private sealed record TokenState(string Value, DateTimeOffset ExpiresAt, DateTimeOffset RefreshAt);
    /// <summary>
    /// The current cached token state, or <see langword="null"/> before a token is issued.
    /// </summary>
    private TokenState? _tokenState;

    /// <summary>
    /// Initializes a new instance of the <see cref="DefaultParallelModelAuthentication"/> class.
    /// </summary>
    /// <param name="defaultParallelModelAuthenticationOptions">The authentication configuration.</param>
    /// <param name="httpClient">The HTTP client used for authentication requests.</param>
    /// <param name="timeProvider">The provider used to obtain the current UTC time.</param>
    internal DefaultParallelModelAuthentication(
        DefaultParallelModelAuthenticationOptions defaultParallelModelAuthenticationOptions,
        HttpClient httpClient,
        TimeProvider timeProvider)
    {
        _defaultParallelModelAuthenticationOptions = defaultParallelModelAuthenticationOptions;
        _httpClient = httpClient;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Retrieves the available OAuth scopes from the authentication API.
    /// </summary>
    /// <param name="cancellationToken">A token that can be used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation and returns a read-only list of valid scopes, deduplicated by trimmed name.</returns>
    /// <remarks>
    /// Accepts either a JSON array or an object containing a scopes array. Scope names are compared using ordinal comparison.
    /// </remarks>
    /// <exception cref="ParallelModelResponseDecodeException">The response is malformed, contains an invalid scope, or contains no valid scopes.</exception>
    /// <exception cref="ParallelModelAuthenticationException">The authentication API returns an unsuccessful HTTP response after applicable retries.</exception>
    /// <exception cref="ParallelModelTransportException">An authentication transport failure cannot be recovered.</exception>
    /// <exception cref="OperationCanceledException">The operation is cancelled or its configured timeout expires.</exception>
    public async Task<IReadOnlyList<ScopeModel>> GetScopesAsync(CancellationToken cancellationToken = default)
    {
        CancellationTokenSource cancellationTokenSource = CancellationTokenSource
            .CreateLinkedTokenSource(cancellationToken);
        cancellationTokenSource
            .CancelAfter(_defaultParallelModelAuthenticationOptions.Timeout);
        HttpResponseMessage httpResponseMessage = await SendAuthAsync(
            HttpMethod.Get, "api/v1/scope/getall", null, cancellationTokenSource.Token)
            .ConfigureAwait(false);
        JsonDocument jsonDocument = await ParseJsonAsync(httpResponseMessage, cancellationTokenSource.Token)
            .ConfigureAwait(false);
        JsonElement jsonElementRoot = jsonDocument.RootElement;
        JsonElement jsonElementItems = jsonElementRoot;
        if (jsonElementRoot.ValueKind == JsonValueKind.Object)
        {
            string? error = ApiErrorFactory.TextProperty(jsonElementRoot, "error");
            string? description = ApiErrorFactory.TextProperty(jsonElementRoot, "error_description");
            if (!string.IsNullOrEmpty(error) || !string.IsNullOrEmpty(description))
            {
                throw ApiErrorFactory.OAuthError(error ?? "oauth_error", description);
            }
            if (jsonElementRoot.TryGetProperty("scopes", out var wrapped))
                jsonElementItems = wrapped;
        }
        if (jsonElementItems.ValueKind != JsonValueKind.Array)
        {
            throw new ParallelModelResponseDecodeException(
                "Unexpected OAuth scopes response; expected a scopes array."
            );
        }
        List<ScopeModel> scopes = new List<ScopeModel>();
        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonElement jsonElement in jsonElementItems.EnumerateArray())
        {
            ScopeModel? scopeModel;
            try
            {
                scopeModel = jsonElement.Deserialize<ScopeModel>();
            }
            catch (JsonException)
            {
                throw new ParallelModelResponseDecodeException(
                    "OAuth scope response contains an invalid scope object."
                );
            }
            if (scopeModel == null ||
                scopeModel.Id == Guid.Empty ||
                string.IsNullOrWhiteSpace(scopeModel.Name))
            {
                throw new ParallelModelResponseDecodeException(
                    "OAuth scope response includes an invalid scope."
                );
            }
            scopeModel.Name = scopeModel.Name.Trim();
            if (names.Add(scopeModel.Name))
                scopes.Add(scopeModel);
        }
        if (scopes.Count == 0)
        {
            throw new ParallelModelResponseDecodeException("OAuth server returned no valid scopes.");
        }
        return scopes;
    }

    /// <summary>
    /// Authenticates with the API by requesting a new access token, replacing any cached token.
    /// </summary>
    /// <param name="cancellationToken">A token that can be used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation and returns the access token.</returns>
    public Task<string> AuthenticateAsync(CancellationToken cancellationToken = default)
        => RefreshAsync(cancellationToken);

    /// <summary>
    /// Returns a cached access token when it is still usable, or requests a new token.
    /// </summary>
    /// <param name="cancellationToken">A token that can be used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation and returns the access token.</returns>
    /// <remarks>
    /// When automatic refresh is enabled, cached tokens are considered usable only before their proactive refresh threshold.
    /// </remarks>
    public async Task<string> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        if (GetCachedToken() is { } cached)
            return cached;
        await _semaphoreSlim.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (GetCachedToken() is { } token)
                return token;
            await IssueTokenAsync(cancellationToken).ConfigureAwait(false);
            return Volatile.Read(ref _tokenState)!.Value;
        }
        finally
        {
            _semaphoreSlim.Release();
        }
    }

    /// <summary>
    /// Requests a new access token and replaces the cached token regardless of its current validity.
    /// </summary>
    /// <param name="cancellationToken">A token that can be used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation and returns the access token.</returns>
    public async Task<string> RefreshAsync(CancellationToken cancellationToken = default)
    {
        await _semaphoreSlim.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await IssueTokenAsync(cancellationToken).ConfigureAwait(false);
            return Volatile.Read(ref _tokenState)!.Value;
        }
        finally
        {
            _semaphoreSlim.Release();
        }
    }

    /// <summary>
    /// Obtains a replacement token after a previously issued token has been rejected.
    /// </summary>
    /// <param name="rejectedToken">The access token that was rejected.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation and returns the access token.</returns>
    /// <remarks>
    /// Reuses a different, unexpired cached token if another caller has already replaced the rejected token; otherwise requests a new token.
    /// </remarks>
    /// <exception cref="ArgumentNullException">The rejected token is null.</exception>
    /// <exception cref="ArgumentException">The rejected token is empty or consists only of white-space characters.</exception>
    public async Task<string> RefreshIfRejectedAsync(
        string rejectedToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rejectedToken);
        await _semaphoreSlim.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            TokenState? tokenState = Volatile.Read(ref _tokenState);
            if (tokenState is not null &&
                !string.Equals(tokenState.Value, rejectedToken, StringComparison.Ordinal) &&
                _timeProvider.GetUtcNow() < tokenState.ExpiresAt)
                return tokenState.Value;
            await IssueTokenAsync(cancellationToken).ConfigureAwait(false);
            return Volatile.Read(ref _tokenState)!.Value;
        }
        finally
        {
            _semaphoreSlim.Release();
        }
    }

    /// <summary>
    /// Checks whether the cached token is usable under the configured refresh policy.
    /// </summary>
    /// <returns>The cached access token, or <see langword="null"/> if no usable token is available.</returns>
    private string? GetCachedToken()
    {
        TokenState? state = Volatile.Read(ref _tokenState);
        if (state is null)
            return null;
        DateTimeOffset validUntil = _defaultParallelModelAuthenticationOptions.AutoRefreshToken
            ? state.RefreshAt
            : state.ExpiresAt;
        return _timeProvider.GetUtcNow() < validUntil ? state.Value : null;
    }


    /// <summary>
    /// Retrieves available scopes, exchanges the configured credentials for a bearer token and updates the cached token state.
    /// </summary>
    /// <param name="cancellationToken">A token that can be used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    /// The exchange currently requests a fixed set of shared blob and health scopes. Effective expiration and refresh thresholds are calculated from the returned lifetime and configured refresh margin.
    /// </remarks>
    /// <exception cref="ParallelModelResponseDecodeException">The scopes or token response cannot be decoded or fails validation.</exception>
    private async Task IssueTokenAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ScopeModel> scopeModelList =
            await GetScopesAsync(cancellationToken)
                .ConfigureAwait(false);
        Dictionary<string, string> data = new Dictionary<string, string>()
        {
            ["grant_type"] = _defaultParallelModelAuthenticationOptions.GrantType,
            ["client_id"] = _defaultParallelModelAuthenticationOptions.ClientId,
            ["client_secret"] = _defaultParallelModelAuthenticationOptions.ClientSecret,
            ["scope"] = "shared.blob.delete shared.blob.download shared.blob.read shared.blob.upload shared.blob.write shared.health.read"
            //["scope"] = string.Join(
            //    " ",
            //    scopeModelList.Select(scopeModel => scopeModel.Name)
            //)
        };
        CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cancellationTokenSource.CancelAfter(_defaultParallelModelAuthenticationOptions.Timeout);
        HttpResponseMessage httpResponseMessage =
            await SendAuthAsync(
                HttpMethod.Post,
                "api/v1/authorization/exchange",
                data,
                cancellationTokenSource.Token
            ).ConfigureAwait(false);
        JsonDocument bodyJsonDocument = await ParseJsonAsync(
            httpResponseMessage,
            cancellationTokenSource.Token
        ).ConfigureAwait(false);
        JsonElement rootJsonElement = bodyJsonDocument.RootElement;
        if (rootJsonElement.ValueKind != JsonValueKind.Object)
        {
            throw new ParallelModelResponseDecodeException(
                "OAuth token response must be a JSON object."
            );
        }
        string? oauthError = ApiErrorFactory.TextProperty(rootJsonElement, "error");
        string? description = ApiErrorFactory.TextProperty(rootJsonElement, "error_description");
        if (!string.IsNullOrEmpty(oauthError) ||
            !string.IsNullOrEmpty(description))
        {
            throw ApiErrorFactory.OAuthError(oauthError ?? "oauth_error", description);
        }
        AccessTokenResponseModel? accessTokenResponseModel;
        try
        {
            accessTokenResponseModel = rootJsonElement.Deserialize<AccessTokenResponseModel>();
        }
        catch (JsonException)
        {
            throw new ParallelModelResponseDecodeException("OAuth token response could not be deserialized.");
        }
        if (accessTokenResponseModel == null ||
            string.IsNullOrWhiteSpace(accessTokenResponseModel.AccessToken))
        {
            throw new ParallelModelResponseDecodeException(
                "OAuth token response is missing access_token."
            );
        }
        if (!string.Equals(
            accessTokenResponseModel.TokenType,
            "Bearer",
            StringComparison.OrdinalIgnoreCase))
        {
            throw new ParallelModelResponseDecodeException(
                "OAuth token response has an unsupported token_type."
            );
        }
        if (accessTokenResponseModel.ExpiresIn <= 0)
        {
            throw new ParallelModelResponseDecodeException(
                "OAuth token response contains invalid expires_in seconds."
            );
        }
        double seconds = Math.Min(accessTokenResponseModel.ExpiresIn, 365.0 * 24 * 60 * 60);
        double safetySeconds = Math.Min(30.0, seconds * 0.1);
        double proactiveSeconds = Math
            .Min(_defaultParallelModelAuthenticationOptions.RefreshBeforeExpiry.TotalSeconds, seconds * 0.5);
        double refreshMarginSeconds = Math.Max(safetySeconds, proactiveSeconds);
        DateTimeOffset receivedAt = _timeProvider.GetUtcNow();
        Volatile.Write(
            ref _tokenState,
            new TokenState(
                accessTokenResponseModel.AccessToken,
                receivedAt.AddSeconds(seconds - safetySeconds),
                receivedAt.AddSeconds(seconds - refreshMarginSeconds)
            )
        );
    }

    /// <summary>
    /// Sends an HTTP request to the authentication API with regional routing and retry handling.
    /// </summary>
    /// <param name="method">The HTTP method to use.</param>
    /// <param name="route">The route relative to the authentication API base URI.</param>
    /// <param name="form">Optional form-encoded request fields.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation and returns the successful HTTP response.</returns>
    /// <remarks>
    /// Retries eligible transport failures and transient HTTP status codes up to the configured retry limit.
    /// </remarks>
    /// <exception cref="ParallelModelAuthenticationException">The API returns an unsuccessful response that is not retried further.</exception>
    /// <exception cref="ParallelModelTransportException">The HTTP transport fails or a request times out without an eligible retry.</exception>
    /// <exception cref="OperationCanceledException">Cancellation is requested through the supplied token.</exception>
    private async Task<HttpResponseMessage> SendAuthAsync(
        HttpMethod method,
        string route,
        IDictionary<string, string>? form,
        CancellationToken cancellationToken)
    {
        Uri uri = new($"{_defaultParallelModelAuthenticationOptions.AuthBaseUri.AbsoluteUri.TrimEnd('/')}/{route}");
        int maxRetries = _defaultParallelModelAuthenticationOptions.MaxRetries;
        for (int retryCount = 0; ; retryCount++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using HttpRequestMessage request = new(method, uri);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.TryAddWithoutValidation(
                "X-ParallelModel-Region", _defaultParallelModelAuthenticationOptions.Region);
            if (form is not null)
                request.Content = new FormUrlEncodedContent(form);
            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException) when (retryCount < maxRetries)
            {
                await Task.Delay(GetRetryDelay(retryCount), cancellationToken).ConfigureAwait(false);
                continue;
            }
            catch (HttpRequestException ex)
            {
                throw new ParallelModelTransportException("OAuth HTTP transport failed.", ex);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && retryCount < maxRetries)
            {
                await Task.Delay(GetRetryDelay(retryCount), cancellationToken).ConfigureAwait(false);
                continue;
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                throw new ParallelModelTransportException("OAuth HTTP request timed out.", ex);
            }
            if (response.IsSuccessStatusCode)
                return response;
            if (IsTransientStatusCode(response.StatusCode) && retryCount < maxRetries)
            {
                TimeSpan delay = GetRetryDelay(retryCount, response);
                response.Dispose();
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                continue;
            }
            using (response)
            {
                ParallelModelApiException apiException = await ApiErrorFactory.FromResponseAsync(
                    response,
                    "OAuth authentication request failed",
                    cancellationToken).ConfigureAwait(false);
                throw new ParallelModelAuthenticationException(
                    apiException.Message,
                    apiException.StatusCode,
                    apiException.ErrorCode,
                    apiException.Detail,
                    apiException.TraceId,
                    apiException.RequestId,
                    apiException.ValidationErrors,
                    apiException.RetryAfter);
            }
        }
    }

    /// <summary>
    /// Determines whether an HTTP status code is eligible for retry.
    /// </summary>
    /// <param name="statusCode">The HTTP status code to inspect.</param>
    /// <returns><see langword="true"/> for request timeout, rate limiting or the selected transient server errors; otherwise, <see langword="false"/>.</returns>
    private static bool IsTransientStatusCode(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests
            or HttpStatusCode.InternalServerError
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;

    /// <summary>
    /// Calculates the delay before retrying an authentication request.
    /// </summary>
    /// <param name="retryCount">The zero-based retry attempt index.</param>
    /// <param name="response">An optional HTTP response containing a Retry-After header.</param>
    /// <returns>The positive server-provided retry delay, if available; otherwise an exponential backoff delay capped at five seconds.</returns>
    private TimeSpan GetRetryDelay(int retryCount, HttpResponseMessage? response = null)
    {
        if (response?.Headers.RetryAfter?.Delta is { } delta && delta > TimeSpan.Zero)
            return delta;
        if (response?.Headers.RetryAfter?.Date is { } date)
        {
            TimeSpan remaining = date - _timeProvider.GetUtcNow();
            if (remaining > TimeSpan.Zero)
                return remaining;
        }
        return TimeSpan.FromMilliseconds(Math.Min(5000, 500 * Math.Pow(2, retryCount)));
    }

    /// <summary>
    /// Reads and parses the authentication response body as JSON.
    /// </summary>
    /// <param name="response">The HTTP response containing the JSON body.</param>
    /// <param name="cancellationToken">A token that can be used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation and returns the parsed JSON document.</returns>
    /// <exception cref="ParallelModelResponseDecodeException">The response body contains invalid JSON.</exception>
    private async Task<JsonDocument> ParseJsonAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            throw new ParallelModelResponseDecodeException("OAuth endpoint returned invalid JSON.", ex);
        }
    }
}