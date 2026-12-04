using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureSelection.Models
{
    /// <summary>Represents the response to extraction of a ParallelModel feature selection artifact.</summary>
    public sealed class ParallelModelFeatureSelectionExtractResponseModel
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

        /// <summary>Gets or sets the identifier of the source artifact blob.</summary>
        [JsonPropertyName("source_blob_id")]
        public Guid SourceBlobId
        {
            get; set;
        }

        /// <summary>Gets or sets the identifier of the blob created by artifact extraction.</summary>
        [JsonPropertyName("uploaded_blob_id")]
        public Guid UploadedBlobId
        {
            get; set;
        }

        /// <summary>Gets or sets the name of the associated file.</summary>
        [JsonPropertyName("filename")]
        public string Filename { get; set; } = string.Empty;

        /// <summary>Gets or sets the path of the extracted file within the source artifact.</summary>
        [JsonPropertyName("source_path")]
        public string SourcePath { get; set; } = string.Empty;

        /// <summary>Gets or sets the format of the source artifact.</summary>
        [JsonPropertyName("source_format")]
        public string SourceFormat { get; set; } = string.Empty;

        /// <summary>Gets or sets the size of the extracted file in bytes.</summary>
        [JsonPropertyName("size_bytes")]
        public long SizeBytes
        {
            get; set;
        }

        /// <summary>Gets or sets the hTTP status code reported for the artifact upload.</summary>
        [JsonPropertyName("upload_status_code")]
        public int UploadStatusCode
        {
            get; set;
        }
        /// <summary>Parses the JSON payload into the declared response model.</summary>
        /// <param name="json">The JSON payload to parse.</param>
        /// <returns>The parsed payload represented by the declared return type.</returns>
        public static ParallelModelFeatureSelectionExtractResponseModel FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException(
                    "Response JSON must be non-empty.", nameof(json));

            return JsonSerializer.Deserialize<ParallelModelFeatureSelectionExtractResponseModel>(json)
                ?? throw new JsonException("FeatureSelection extract response JSON was null.");
        }

        /// <summary>Parses the JSON payload into the declared response model.</summary>
        /// <param name="json">The JSON payload to parse.</param>
        /// <returns>The parsed payload represented by the declared return type.</returns>
        public static ParallelModelFeatureSelectionExtractResponseModel FromJson(JsonElement json)
        {
            if (json.ValueKind != JsonValueKind.Object)
                throw new JsonException(
                    "Expected a feature selection extract response JSON object.");

            return json.Deserialize<ParallelModelFeatureSelectionExtractResponseModel>()
                ?? throw new JsonException("FeatureSelection extract response JSON was null.");
        }
    }
}