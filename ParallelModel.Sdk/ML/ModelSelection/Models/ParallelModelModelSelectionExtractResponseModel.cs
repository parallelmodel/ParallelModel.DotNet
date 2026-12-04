using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.ModelSelection.Models
{
    /// <summary>Represents the response to extraction of a ParallelModel model selection artifact.</summary>
    public sealed class ParallelModelModelSelectionExtractResponseModel
    {
        /// <summary>Gets or sets the reported start timestamp of the operation.</summary>
        [JsonPropertyName("start_time")]
        public DateTimeOffset StartTime
        {
            get; set;
        }

        /// <summary>Gets or sets the reported end timestamp of the operation.</summary>
        [JsonPropertyName("end_time")]
        public DateTimeOffset EndTime
        {
            get; set;
        }

        /// <summary>Gets or sets the elapsed time reported by the service, in milliseconds.</summary>
        [JsonPropertyName("elapsed_milliseconds")]
        public double ElapsedMilliseconds
        {
            get; set;
        }

        /// <summary>Gets or sets the job or operation status reported by the service.</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        /// <summary>Gets or sets the identifier of the ParallelModel model.</summary>
        [JsonPropertyName("model_id")]
        public Guid ModelId
        {
            get; set;
        }

        /// <summary>Gets or sets the identifier of the source blob used for extraction.</summary>
        [JsonPropertyName("source_blob_id")]
        public Guid SourceBlobId
        {
            get; set;
        }

        /// <summary>Gets or sets the identifier of the blob uploaded during extraction.</summary>
        [JsonPropertyName("uploaded_blob_id")]
        public Guid UploadedBlobId
        {
            get; set;
        }

        /// <summary>Gets or sets the name of the associated file.</summary>
        [JsonPropertyName("filename")]
        public string Filename { get; set; } = string.Empty;

        /// <summary>Gets or sets the path of the extracted file in the source artifact.</summary>
        [JsonPropertyName("source_path")]
        public string SourcePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the format of the extraction source.</summary>
        [JsonPropertyName("source_format")]
        public string SourceFormat { get; set; } = string.Empty;

        /// <summary>Gets or sets the size of the associated file, in bytes.</summary>
        [JsonPropertyName("size_bytes")]
        public long SizeBytes
        {
            get; set;
        }

        /// <summary>Gets or sets the status code reported for the extracted file upload.</summary>
        [JsonPropertyName("upload_status_code")]
        public int UploadStatusCode
        {
            get; set;
        }
        /// <summary>Parses the JSON payload into the declared response model.</summary>
        /// <param name="json">The JSON payload to parse.</param>
        /// <returns>The parsed payload represented by the declared return type.</returns>
        public static ParallelModelModelSelectionExtractResponseModel FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException(
                    "Response JSON must be non-empty.", nameof(json));

            return JsonSerializer.Deserialize<ParallelModelModelSelectionExtractResponseModel>(json)
                ?? throw new JsonException("ModelSelection extract response JSON was null.");
        }

        /// <summary>Parses the JSON payload into the declared response model.</summary>
        /// <param name="json">The JSON payload to parse.</param>
        /// <returns>The parsed payload represented by the declared return type.</returns>
        public static ParallelModelModelSelectionExtractResponseModel FromJson(JsonElement json)
        {
            if (json.ValueKind != JsonValueKind.Object)
                throw new JsonException(
                    "Expected a model selection extract response JSON object.");

            return json.Deserialize<ParallelModelModelSelectionExtractResponseModel>()
                ?? throw new JsonException("ModelSelection extract response JSON was null.");
        }
    }
}
