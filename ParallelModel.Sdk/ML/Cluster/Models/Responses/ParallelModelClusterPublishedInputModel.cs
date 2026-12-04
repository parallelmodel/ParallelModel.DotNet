using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    public abstract class ParallelModelClusterPublishedInputModel<TClassifierParams>
    {
        [JsonPropertyName("train_blob_id")]
        public required Guid TrainBlobId { get; init; }

        [JsonPropertyName("train_encryption_key")]
        public required string TrainEncryptionKey { get; init; }

        [JsonPropertyName("classifier_type")]
        public required string ClassifierType { get; init; }

        [JsonPropertyName("classifier_params")]
        public required TClassifierParams ClassifierParams { get; init; }

        [JsonPropertyName("text_column")]
        public required string TextColumn { get; init; }

        [JsonPropertyName("file_format")]
        public required string FileFormat { get; init; }

        [JsonPropertyName("vectorizer_params")]
        public required ParallelModelClusterPublishedVectorizerParamsModel VectorizerParams { get; init; }

        [JsonPropertyName("svd_components")]
        public required int SvdComponents { get; init; }
    }

    public abstract class ParallelModelClusterPublishedTrainTestInputModel<TClassifierParams> : ParallelModelClusterPublishedInputModel<TClassifierParams>
    {
        [JsonPropertyName("test_blob_id")]
        public required Guid TestBlobId { get; init; }

        [JsonPropertyName("test_encryption_key")]
        public required string TestEncryptionKey { get; init; }
    }

    public sealed class ParallelModelClusterPublishedVectorizerParamsModel
    {
        [JsonPropertyName("ngram_range")]
        public required List<int> NgramRange { get; init; }

        [JsonPropertyName("min_df")]
        public required int MinDf { get; init; }

        [JsonPropertyName("max_features")]
        public required int MaxFeatures { get; init; }
    }
}
