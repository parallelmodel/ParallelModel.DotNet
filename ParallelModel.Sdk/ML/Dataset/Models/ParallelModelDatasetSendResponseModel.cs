using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

/// <summary>Represents the response to a ParallelModel dataset job submission.</summary>
/// <typeparam name="TAlgorithmParams">The type of the dataset algorithm parameters.</typeparam>
public sealed record ParallelModelDatasetSendResponseModel<TAlgorithmParams>
    where TAlgorithmParams : class
{
    /// <summary>Gets the reported start timestamp of the operation.</summary>
    [JsonPropertyName("start_time")]
    public DateTimeOffset StartTime
    {
        get; init;
    }

    /// <summary>Gets the reported end timestamp of the operation.</summary>
    [JsonPropertyName("end_time")]
    public DateTimeOffset EndTime
    {
        get; init;
    }

    /// <summary>Gets the elapsed time reported by the service, in milliseconds.</summary>
    [JsonPropertyName("elapsed_milliseconds")]
    public double ElapsedMilliseconds
    {
        get; init;
    }

    /// <summary>Gets the job or operation status reported by the service.</summary>
    [JsonPropertyName("status")]
    public string? Status
    {
        get; init;
    }

    /// <summary>Gets the identifier of the job.</summary>
    [JsonPropertyName("job_id")]
    public Guid JobId
    {
        get; init;
    }

    /// <summary>Gets the messaging topic associated with the job.</summary>
    [JsonPropertyName("topic")]
    public string? Topic
    {
        get; init;
    }

    /// <summary>Gets the messaging subscription associated with the job.</summary>
    [JsonPropertyName("subscription")]
    public string? Subscription
    {
        get; init;
    }

    /// <summary>Gets the published request information returned after job submission.</summary>
    [JsonPropertyName("send_request_model")]
    public SendRequestResponse? SendRequestModel
    {
        get; init;
    }

    /// <summary>Contains the published dataset job request and messaging metadata.</summary>
    public sealed record SendRequestResponse
    {
        /// <summary>Gets the identifier of the job.</summary>
        [JsonPropertyName("job_id")]
        public Guid JobId
        {
            get; init;
        }

        /// <summary>Gets the structured JSON payload of the submitted request.</summary>
        [JsonPropertyName("json")]
        public SendRequestJson? Json
        {
            get; init;
        }

        /// <summary>Gets the messaging topic associated with the job.</summary>
        [JsonPropertyName("topic")]
        public string? Topic
        {
            get; init;
        }

        /// <summary>Gets the messaging subscription associated with the job.</summary>
        [JsonPropertyName("subscription")]
        public string? Subscription
        {
            get; init;
        }
    }

    /// <summary>Contains the structured payload of the published dataset job request.</summary>
    public sealed record SendRequestJson
    {
        /// <summary>Gets the identifier of the job.</summary>
        [JsonPropertyName("job_id")]
        public Guid JobId
        {
            get; init;
        }

        /// <summary>Gets the identifier of the ParallelModel model.</summary>
        [JsonPropertyName("model_id")]
        public Guid ModelId
        {
            get; init;
        }

        /// <summary>Gets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        public ParallelModelDatasetSendRequestModel<TAlgorithmParams>.InputModel? Input
        {
            get; init;
        }

        /// <summary>Gets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        public int? RequestTimeoutSeconds
        {
            get; init;
        }

        /// <summary>Gets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        public OutputResponse? Output
        {
            get; init;
        }
    }

    /// <summary>Contains the output metadata reported in the published dataset request.</summary>
    public sealed record OutputResponse
    {
        /// <summary>Gets the name associated with this configuration or output.</summary>
        [JsonPropertyName("name")]
        public string? Name
        {
            get; init;
        }

        /// <summary>Gets the descriptive text for the output.</summary>
        [JsonPropertyName("description")]
        public string? Description
        {
            get; init;
        }

        /// <summary>Gets the record type designation for the output.</summary>
        [JsonPropertyName("record_type")]
        public string? RecordType
        {
            get; init;
        }

        /// <summary>Gets the storage access tier for the output.</summary>
        [JsonPropertyName("access_tier")]
        public string? AccessTier
        {
            get; init;
        }

        /// <summary>Gets the tags associated with the output.</summary>
        [JsonPropertyName("tags")]
        public List<string>? Tags
        {
            get; init;
        }

        /// <summary>Gets the encryption key associated with the output.</summary>
        [JsonPropertyName("encryption_key")]
        public string? EncryptionKey
        {
            get; init;
        }
    }
}