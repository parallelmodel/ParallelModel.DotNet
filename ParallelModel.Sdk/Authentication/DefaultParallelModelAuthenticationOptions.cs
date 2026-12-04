using ParallelModel.Sdk.Exceptions;

namespace ParallelModel.Sdk.Authentication;

/// <summary>
/// Defines authentication, API endpoint, timeout and token refresh settings for the ParallelModel SDK.
/// </summary>
public sealed class DefaultParallelModelAuthenticationOptions
{
    /// <summary>
    /// Gets or sets the OAuth grant type sent during token exchange. Defaults to client_credentials.
    /// </summary>
    public string GrantType { get; set; } = "client_credentials";
    /// <summary>
    /// Gets or sets the region sent in the X-ParallelModel-Region request header.
    /// </summary>
    public string Region { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the OAuth client identifier.
    /// </summary>
    public string ClientId { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the OAuth client secret used during token exchange.
    /// </summary>
    public string ClientSecret { get; set; } = string.Empty;
    /// <summary>
    /// Gets or sets the base URI of the authentication API. Defaults to https://api.parallelmodel.io/auth/.
    /// </summary>
    public Uri AuthBaseUri { get; set; } = new("https://api.parallelmodel.io/auth/");
    /// <summary>
    /// Gets or sets the base URI of the core API. Defaults to https://api.parallelmodel.io/core/.
    /// </summary>
    public Uri CoreBaseUri { get; set; } = new("https://api.parallelmodel.io/core/");
    /// <summary>
    /// Gets or sets the timeout applied to authentication operations. Defaults to 30 seconds.
    /// </summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
    /// <summary>
    /// Gets or sets the maximum number of retries for eligible request failures. Defaults to three and must be between zero and ten.
    /// </summary>
    public int MaxRetries { get; set; } = 3;
    /// <summary>
    /// Gets or sets whether cached access tokens become unusable at the proactive refresh threshold rather than at effective expiration. Defaults to <see langword="true"/>.
    /// </summary>
    public bool AutoRefreshToken { get; set; } = true;
    /// <summary>
    /// Gets or sets the configured preference for retrying unauthorized requests. Defaults to <see langword="true"/>.
    /// </summary>
    public bool RetryOnUnauthorized { get; set; } = true;
    /// <summary>
    /// Gets or sets the requested proactive token refresh interval before expiration. Defaults to one minute.
    /// </summary>
    public TimeSpan RefreshBeforeExpiry { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Validates required credentials, regional configuration, API URIs, timeout and retry limits.
    /// </summary>
    /// <exception cref="ParallelModelConfigurationException">A required value is missing or a validated setting is invalid.</exception>
    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(Region))
            throw new ParallelModelConfigurationException("Region must be provided.");
        if (string.IsNullOrWhiteSpace(ClientId))
            throw new ParallelModelConfigurationException("ClientId must be provided.");
        if (string.IsNullOrWhiteSpace(ClientSecret))
            throw new ParallelModelConfigurationException("ClientSecret must be provided.");
        ValidateUri(AuthBaseUri, nameof(AuthBaseUri));
        ValidateUri(CoreBaseUri, nameof(CoreBaseUri));
        ValidateTimeout(Timeout);
        if (MaxRetries < 0 || MaxRetries > 10)
            throw new ParallelModelConfigurationException("MaxRetries must be between 0 and 10.");
    }

    /// <summary>
    /// Validates that an API URI is absolute, uses HTTP or HTTPS, and contains no credentials, query or fragment.
    /// </summary>
    /// <param name="uri">The URI to validate.</param>
    /// <param name="name">The configuration setting name used in error messages.</param>
    /// <exception cref="ParallelModelConfigurationException">The URI does not meet the required conditions.</exception>
    private static void ValidateUri(Uri? uri, string name)
    {
        if (uri is null || !uri.IsAbsoluteUri ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
            throw new ParallelModelConfigurationException($"{name} must be an absolute HTTP(S) URL without credentials or a query.");
    }

    /// <summary>
    /// Validates the configured timeout.
    /// </summary>
    /// <param name="timeout">The timeout value to validate.</param>
    /// <exception cref="ParallelModelConfigurationException">The timeout is not positive or exceeds 30 days.</exception>
    internal static void ValidateTimeout(TimeSpan timeout)
    {
        if (timeout <= TimeSpan.Zero || timeout > TimeSpan.FromDays(30))
            throw new ParallelModelConfigurationException("Timeout must be positive and at most 30 days.");
    }
}