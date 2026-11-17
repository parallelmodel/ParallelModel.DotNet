using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Converters
{
    public sealed class FlexibleGuidJsonConverter : JsonConverter<Guid>
    {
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
        public override void Write(
            Utf8JsonWriter writer,
            Guid value,
            JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString("D"));
        }
    }
}