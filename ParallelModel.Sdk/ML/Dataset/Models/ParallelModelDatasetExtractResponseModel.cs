using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models
{
    public sealed class ParallelModelDatasetExtractResponseModel
    {
        [JsonPropertyName("start_time")]
        public DateTimeOffset StartTime
        {
            get; set;
        }

        [JsonPropertyName("end_time")]
        public DateTimeOffset EndTime
        {
            get; set;
        }

        [JsonPropertyName("elapsed_milliseconds")]
        public double ElapsedMilliseconds
        {
            get; set;
        }

        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("model_id")]
        public Guid ModelId
        {
            get; set;
        }

        [JsonPropertyName("source_blob_id")]
        public Guid SourceBlobId
        {
            get; set;
        }

        [JsonPropertyName("uploaded_blob_id")]
        public Guid UploadedBlobId
        {
            get; set;
        }

        [JsonPropertyName("filename")]
        public string Filename { get; set; } = string.Empty;

        [JsonPropertyName("source_path")]
        public string SourcePath { get; set; } = string.Empty;

        [JsonPropertyName("source_format")]
        public string SourceFormat { get; set; } = string.Empty;

        [JsonPropertyName("size_bytes")]
        public long SizeBytes
        {
            get; set;
        }

        [JsonPropertyName("upload_status_code")]
        public int UploadStatusCode
        {
            get; set;
        }
        public static ParallelModelDatasetExtractResponseModel FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException(
                    "Response JSON must be non-empty.", nameof(json));

            return JsonSerializer.Deserialize<ParallelModelDatasetExtractResponseModel>(json)
                ?? throw new JsonException("Dataset extract response JSON was null.");
        }

        // Deserialize from a JsonElement
        public static ParallelModelDatasetExtractResponseModel FromJson(JsonElement json)
        {
            if (json.ValueKind != JsonValueKind.Object)
                throw new JsonException(
                    "Expected a dataset extract response JSON object.");

            return json.Deserialize<ParallelModelDatasetExtractResponseModel>()
                ?? throw new JsonException("Dataset extract response JSON was null.");
        }
    }
}
