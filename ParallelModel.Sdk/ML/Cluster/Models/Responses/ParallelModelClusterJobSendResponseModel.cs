using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Represents the response to submission of a ParallelModel cluster job.</summary>
    /// <typeparam name="TInput">The type of the job input configuration.</typeparam>
    public abstract class ParallelModelClusterJobSendResponseModel<TInput> : ParallelModelClusterJobResponseModel
    {
        /// <summary>Gets the identifier of the job.</summary>
        [JsonPropertyName("job_id")]
        public required Guid JobId { get; init; }

        /// <summary>Gets the job or operation status reported by the service.</summary>
        [JsonPropertyName("status")]
        public required string Status { get; init; }

        /// <summary>Gets the messaging topic associated with the job.</summary>
        [JsonPropertyName("topic")]
        public required string Topic { get; init; }

        /// <summary>Gets the messaging subscription associated with the job.</summary>
        [JsonPropertyName("subscription")]
        public required string Subscription { get; init; }

        /// <summary>Gets the published request information returned after job submission.</summary>
        [JsonPropertyName("send_request_model")]
        public required ParallelModelClusterPublishedRequestModel<TInput> SendRequestModel { get; init; }
    }

    /// <summary>Contains the published request and messaging information for ParallelModel cluster jobs.</summary>
    /// <typeparam name="TInput">The type of the job input configuration.</typeparam>
    public sealed class ParallelModelClusterPublishedRequestModel<TInput>
    {
        /// <summary>Gets the identifier of the job.</summary>
        [JsonPropertyName("job_id")]
        public required Guid JobId { get; init; }

        /// <summary>Gets the structured JSON payload of the submitted request.</summary>
        [JsonPropertyName("json")]
        public required ParallelModelClusterPublishedPayloadModel<TInput> Json { get; init; }

        /// <summary>Gets the messaging topic associated with the job.</summary>
        [JsonPropertyName("topic")]
        public required string Topic { get; init; }

        /// <summary>Gets the messaging subscription associated with the job.</summary>
        [JsonPropertyName("subscription")]
        public required string Subscription { get; init; }
    }

    /// <summary>Contains the JSON payload published for ParallelModel cluster job submission.</summary>
    /// <typeparam name="TInput">The type of the job input configuration.</typeparam>
    public sealed class ParallelModelClusterPublishedPayloadModel<TInput>
    {
        /// <summary>Gets the identifier of the job.</summary>
        [JsonPropertyName("job_id")]
        public required Guid JobId { get; init; }

        /// <summary>Gets the identifier of the ParallelModel model.</summary>
        [JsonPropertyName("model_id")]
        public required Guid ModelId { get; init; }

        /// <summary>Gets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        public required TInput Input { get; init; }

        /// <summary>Gets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        public required int RequestTimeoutSeconds { get; init; }

        /// <summary>Gets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        public required ParallelModelClusterPublishedOutputModel Output { get; init; }

        /// <summary>Gets the evaluation configuration or data associated with the job.</summary>
        [JsonPropertyName("evaluation")]
        public JsonElement? Evaluation { get; init; }

        /// <summary>Gets the whether graph or plot generation is requested.</summary>
        [JsonPropertyName("generate_graphs")]
        public required bool GenerateGraphs { get; init; }
    }
}
