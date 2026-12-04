using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Converters
{
    /// <summary>
    /// Converts GUID values between JSON strings and their .NET representation.
    /// </summary>
    public sealed class FlexibleGuidJsonConverter : JsonConverter<Guid>
    {
        /// <summary>
        /// Reads a GUID from the current JSON string value.
        /// </summary>
        /// <param name="reader">The JSON reader positioned at the value to convert.</param>
        /// <param name="typeToConvert">The target type for conversion.</param>
        /// <param name="options">The serializer options for the conversion.</param>
        /// <returns>The parsed GUID.</returns>
        /// <exception cref="JsonException">The string cannot be parsed as a GUID.</exception>
        public override Guid Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            string? value = reader.GetString();
            if (Guid.TryParse(value, out Guid result))
                return result;
            throw new JsonException(
                $"Invalid GUID format: '{value}'.");
        }
        /// <summary>
        /// Writes a GUID as a JSON string using the standard D format.
        /// </summary>
        /// <param name="writer">The JSON writer to receive the value.</param>
        /// <param name="value">The GUID to write.</param>
        /// <param name="options">The serializer options for the conversion.</param>
        public override void Write(
            Utf8JsonWriter writer,
            Guid value,
            JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString("D"));
        }
    }
}