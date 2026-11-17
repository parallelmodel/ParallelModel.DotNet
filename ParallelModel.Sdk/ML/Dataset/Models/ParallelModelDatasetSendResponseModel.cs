using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

public sealed record ParallelModelDatasetSendResponseModel<TAlgorithmParams>
    where TAlgorithmParams : class
{
    [JsonPropertyName("start_time")]
    public DateTimeOffset StartTime
    {
        get; init;
    }

    [JsonPropertyName("end_time")]
    public DateTimeOffset EndTime
    {
        get; init;
    }

    [JsonPropertyName("elapsed_milliseconds")]
    public double ElapsedMilliseconds
    {
        get; init;
    }

    [JsonPropertyName("status")]
    public string? Status
    {
        get; init;
    }

    [JsonPropertyName("job_id")]
    public Guid JobId
    {
        get; init;
    }

    [JsonPropertyName("topic")]
    public string? Topic
    {
        get; init;
    }

    [JsonPropertyName("subscription")]
    public string? Subscription
    {
        get; init;
    }

    [JsonPropertyName("send_request_model")]
    public SendRequestResponse? SendRequestModel
    {
        get; init;
    }

    public sealed record SendRequestResponse
    {
        [JsonPropertyName("job_id")]
        public Guid JobId
        {
            get; init;
        }

        [JsonPropertyName("json")]
        public SendRequestJson? Json
        {
            get; init;
        }

        [JsonPropertyName("topic")]
        public string? Topic
        {
            get; init;
        }

        [JsonPropertyName("subscription")]
        public string? Subscription
        {
            get; init;
        }
    }

    public sealed record SendRequestJson
    {
        [JsonPropertyName("job_id")]
        public Guid JobId
        {
            get; init;
        }

        [JsonPropertyName("model_id")]
        public Guid ModelId
        {
            get; init;
        }

        [JsonPropertyName("input")]
        public ParallelModelDatasetSendRequestModel<TAlgorithmParams>.InputModel? Input
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        public int? RequestTimeoutSeconds
        {
            get; init;
        }

        [JsonPropertyName("output")]
        public OutputResponse? Output
        {
            get; init;
        }
    }

    public sealed record OutputResponse
    {
        [JsonPropertyName("name")]
        public string? Name
        {
            get; init;
        }

        [JsonPropertyName("description")]
        public string? Description
        {
            get; init;
        }

        [JsonPropertyName("record_type")]
        public string? RecordType
        {
            get; init;
        }

        [JsonPropertyName("access_tier")]
        public string? AccessTier
        {
            get; init;
        }

        [JsonPropertyName("tags")]
        public List<string>? Tags
        {
            get; init;
        }

        [JsonPropertyName("encryption_key")]
        public string? EncryptionKey
        {
            get; init;
        }
    }
}