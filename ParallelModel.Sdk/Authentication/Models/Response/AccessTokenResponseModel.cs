using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Authentication.Models.Authentication
{
    public sealed class AccessTokenResponseModel
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("token_type")]
        public string TokenType { get; set; } = string.Empty;

        [JsonPropertyName("expires_in")]
        public int ExpiresIn
        {
            get; set;
        }
    }
}