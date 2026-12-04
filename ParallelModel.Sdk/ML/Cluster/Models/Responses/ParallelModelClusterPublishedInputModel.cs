using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Responses
{
    /// <summary>Contains the published input configuration for ParallelModel cluster jobs.</summary>
    /// <typeparam name="TClassifierParams">The type of the estimator parameters.</typeparam>
    public abstract class ParallelModelClusterPublishedInputModel<TClassifierParams>
    {
        /// <summary>Gets the identifier of the blob containing training data.</summary>
        [JsonPropertyName("train_blob_id")]
        public required Guid TrainBlobId { get; init; }

        /// <summary>Gets the encryption key for the training data blob.</summary>
        [JsonPropertyName("train_encryption_key")]
        public required string TrainEncryptionKey { get; init; }

        /// <summary>Gets the identifier of the estimator or algorithm to execute.</summary>
        [JsonPropertyName("classifier_type")]
        public required string ClassifierType { get; init; }

        /// <summary>Gets the algorithm-specific estimator parameters.</summary>
        [JsonPropertyName("classifier_params")]
        public required TClassifierParams ClassifierParams { get; init; }

        /// <summary>Gets the name of the column containing input text.</summary>
        [JsonPropertyName("text_column")]
        public required string TextColumn { get; init; }

        /// <summary>Gets the format of the input or reported dataset file.</summary>
        [JsonPropertyName("file_format")]
        public required string FileFormat { get; init; }

        /// <summary>Gets the parameters for converting text into numerical features.</summary>
        [JsonPropertyName("vectorizer_params")]
        public required ParallelModelClusterPublishedVectorizerParamsModel VectorizerParams { get; init; }

        /// <summary>Gets the number of components retained by singular value decomposition.</summary>
        [JsonPropertyName("svd_components")]
        public required int SvdComponents { get; init; }
    }

    /// <summary>Contains the published input configuration, including training and test data, for ParallelModel cluster jobs.</summary>
    /// <typeparam name="TClassifierParams">The type of the estimator parameters.</typeparam>
    public abstract class ParallelModelClusterPublishedTrainTestInputModel<TClassifierParams> : ParallelModelClusterPublishedInputModel<TClassifierParams>
    {
        /// <summary>Gets the identifier of the blob containing test data.</summary>
        [JsonPropertyName("test_blob_id")]
        public required Guid TestBlobId { get; init; }

        /// <summary>Gets the encryption key for the test data blob.</summary>
        [JsonPropertyName("test_encryption_key")]
        public required string TestEncryptionKey { get; init; }
    }

    /// <summary>Contains the published text vectorization parameters for ParallelModel cluster jobs.</summary>
    public sealed class ParallelModelClusterPublishedVectorizerParamsModel
    {
        /// <summary>Gets the lower and upper bounds of the token n-gram range.</summary>
        [JsonPropertyName("ngram_range")]
        public required List<int> NgramRange { get; init; }

        /// <summary>Gets the minimum document frequency for vocabulary terms.</summary>
        [JsonPropertyName("min_df")]
        public required int MinDf { get; init; }

        /// <summary>Gets the maximum number of vocabulary features retained by the text vectorizer.</summary>
        [JsonPropertyName("max_features")]
        public required int MaxFeatures { get; init; }
    }
}
