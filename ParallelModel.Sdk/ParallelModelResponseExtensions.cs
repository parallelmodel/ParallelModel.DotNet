
using ParallelModel.Sdk.Converters;
using System.Text.Json;

namespace ParallelModel.Sdk
{
    public static class ParallelModelResponseExtensions
    {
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