using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Authentication.Models.Authentication
{
    public sealed class ScopeModel
    {
        [JsonPropertyName("id")]
        public Guid Id
        {
            get; set;
        }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("displayName")]
        public string DisplayName { get; set; } = string.Empty;

        [JsonPropertyName("description")]
        public string? Description
        {
            get; set;
        }

        [JsonPropertyName("resources")]
        public List<JsonElement> Resources { get; set; } = new();
    }
}