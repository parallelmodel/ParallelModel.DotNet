using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Authentication.Models.Authentication
{
    /// <summary>
    /// Represents the OAuth access token response returned by the authentication API.
    /// </summary>
    public sealed class AccessTokenResponseModel
    {
        /// <summary>
        /// Gets or sets the access token returned by the OAuth server.
        /// </summary>
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the type of the issued access token, such as Bearer.
        /// </summary>
        [JsonPropertyName("token_type")]
        public string TokenType { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the access token lifetime in seconds.
        /// </summary>
        [JsonPropertyName("expires_in")]
        public int ExpiresIn
        {
            get; set;
        }
    }
}