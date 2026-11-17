using ParallelModel.Sdk.Authentication.Models.Authentication;
using ParallelModel.Sdk.Exceptions;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
namespace ParallelModel.Sdk.Authentication;

public sealed class DefaultParallelModelAuthentication
{
    private readonly HttpClient _httpClient;
    private readonly DefaultParallelModelAuthenticationOptions _defaultParallelModelAuthenticationOptions;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _semaphoreSlim = new SemaphoreSlim(1, 1);
    private sealed record TokenState(string Value, DateTimeOffset ExpiresAt, DateTimeOffset RefreshAt);
    private TokenState? _tokenState;

    internal DefaultParallelModelAuthentication(
        DefaultParallelModelAuthenticationOptions defaultParallelModelAuthenticationOptions,
        HttpClient httpClient,
        TimeProvider timeProvider)
    {
        _defaultParallelModelAuthenticationOptions = defaultParallelModelAuthenticationOptions;
        _httpClient = httpClient;
        _timeProvider = timeProvider;
    }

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

    public Task<string> AuthenticateAsync(CancellationToken cancellationToken = default)
        => RefreshAsync(cancellationToken);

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

    private static bool IsTransientStatusCode(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests
            or HttpStatusCode.InternalServerError
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;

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