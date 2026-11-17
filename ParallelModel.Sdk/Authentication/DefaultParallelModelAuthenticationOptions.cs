using ParallelModel.Sdk.Exceptions;

namespace ParallelModel.Sdk.Authentication;

public sealed class DefaultParallelModelAuthenticationOptions
{
    public string GrantType { get; set; } = "client_credentials";
    public string Region { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public Uri AuthBaseUri { get; set; } = new("https://api.parallelmodel.io/auth/");
    public Uri CoreBaseUri { get; set; } = new("https://api.parallelmodel.io/core/");
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
    public int MaxRetries { get; set; } = 3;
    public bool AutoRefreshToken { get; set; } = true;
    public bool RetryOnUnauthorized { get; set; } = true;
    public TimeSpan RefreshBeforeExpiry { get; set; } = TimeSpan.FromMinutes(1);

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

    private static void ValidateUri(Uri? uri, string name)
    {
        if (uri is null || !uri.IsAbsoluteUri ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
            throw new ParallelModelConfigurationException($"{name} must be an absolute HTTP(S) URL without credentials or a query.");
    }

    internal static void ValidateTimeout(TimeSpan timeout)
    {
        if (timeout <= TimeSpan.Zero || timeout > TimeSpan.FromDays(30))
            throw new ParallelModelConfigurationException("Timeout must be positive and at most 30 days.");
    }
}