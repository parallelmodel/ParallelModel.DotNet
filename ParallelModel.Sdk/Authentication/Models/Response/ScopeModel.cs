using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Authentication.Models.Authentication
{
    /// <summary>
    /// Represents an OAuth scope returned by the authentication API.
    /// </summary>
    public sealed class ScopeModel
    {
        /// <summary>
        /// Gets or sets the unique identifier of the scope.
        /// </summary>
        [JsonPropertyName("id")]
        public Guid Id
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the name of the scope.
        /// </summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the display name of the scope.
        /// </summary>
        [JsonPropertyName("displayName")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional description of the scope.
        /// </summary>
        [JsonPropertyName("description")]
        public string? Description
        {
            get; set;
        }

        /// <summary>
        /// Gets or sets the resources associated with the scope, represented as JSON elements.
        /// </summary>
        [JsonPropertyName("resources")]
        public List<JsonElement> Resources { get; set; } = new();
    }
}