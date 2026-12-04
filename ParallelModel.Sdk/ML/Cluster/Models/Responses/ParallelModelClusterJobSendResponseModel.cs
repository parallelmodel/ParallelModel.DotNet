using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public abstract class ParallelModelClusterJobSendResponseModel<TInput> : ParallelModelClusterJobResponseModel
    {
        [JsonPropertyName("job_id")]
        public required Guid JobId { get; init; }

        [JsonPropertyName("status")]
        public required string Status { get; init; }

        [JsonPropertyName("topic")]
        public required string Topic { get; init; }

        [JsonPropertyName("subscription")]
        public required string Subscription { get; init; }

        [JsonPropertyName("send_request_model")]
        public required ParallelModelClusterPublishedRequestModel<TInput> SendRequestModel { get; init; }
    }

    public sealed class ParallelModelClusterPublishedRequestModel<TInput>
    {
        [JsonPropertyName("job_id")]
        public required Guid JobId { get; init; }

        [JsonPropertyName("json")]
        public required ParallelModelClusterPublishedPayloadModel<TInput> Json { get; init; }

        [JsonPropertyName("topic")]
        public required string Topic { get; init; }

        [JsonPropertyName("subscription")]
        public required string Subscription { get; init; }
    }

    public sealed class ParallelModelClusterPublishedPayloadModel<TInput>
    {
        [JsonPropertyName("job_id")]
        public required Guid JobId { get; init; }

        [JsonPropertyName("model_id")]
        public required Guid ModelId { get; init; }

        [JsonPropertyName("input")]
        public required TInput Input { get; init; }

        [JsonPropertyName("request_timeout_seconds")]
        public required int RequestTimeoutSeconds { get; init; }

        [JsonPropertyName("output")]
        public required ParallelModelClusterPublishedOutputModel Output { get; init; }

        [JsonPropertyName("evaluation")]
        public JsonElement? Evaluation { get; init; }

        [JsonPropertyName("generate_graphs")]
        public required bool GenerateGraphs { get; init; }
    }
}
