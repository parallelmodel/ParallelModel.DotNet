
using ParallelModel.Sdk.Converters;
using System.Text.Json;

namespace ParallelModel.Sdk
{
    /// <summary>
    /// Provides extension methods for converting untyped ParallelModel responses into strongly typed responses.
    /// </summary>
    public static class ParallelModelResponseExtensions
    {
        /// <summary>
        /// Converts the JSON data of an untyped response to the specified reference type while preserving the original status code, response text and headers.
        /// </summary>
        /// <typeparam name="TData">The reference type into which the JSON data is deserialized.</typeparam>
        /// <param name="response">The untyped API response to convert.</param>
        /// <param name="options">Optional JSON serializer settings. A copy is used when supplied, so the original settings are not modified.</param>
        /// <returns>A strongly typed response containing the deserialized data, or null data when the original JSON is absent, undefined or null.</returns>
        /// <exception cref="ArgumentNullException">The response is null.</exception>
        /// <exception cref="JsonException">The JSON data cannot be deserialized into the specified type.</exception>
        /// <exception cref="NotSupportedException">No compatible converter is available for the requested type or one of its members.</exception>
        /// <remarks>
        /// A flexible GUID converter is inserted at the beginning of the serializer converter collection before deserialization.
        /// </remarks>
        public static ParallelModelResponse<TData> AsTyped<TData>(
            this ParallelModelResponse response,
            JsonSerializerOptions? options = null)
            where TData : class
        {
            ArgumentNullException.ThrowIfNull(response);
            JsonSerializerOptions serializerOptions =
                options is null
                    ? new JsonSerializerOptions()
                    : new JsonSerializerOptions(options);
            serializerOptions.Converters.Insert(0, new FlexibleGuidJsonConverter());
            TData? data = null;
            if (response.Data is JsonElement element &&
                element.ValueKind is not (
                    JsonValueKind.Undefined or JsonValueKind.Null))
            {
                data = element.Deserialize<TData>(
                    serializerOptions);
            }
            return new ParallelModelResponse<TData>(
                response.StatusCode,
                data,
                response.Text,
                response.Headers);
        }
    }
}