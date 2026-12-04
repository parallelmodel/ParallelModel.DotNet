using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Requests
{
    public sealed class AgglomerativeClusteringJobSendRequestModel : IParallelModelClusterSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required AgglomerativeClusteringInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelClusterOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class AgglomerativeClusteringInputModel : IValidatableObject
        {
            [JsonPropertyName("train_blob_id")]
            [Required]
            public required Guid TrainBlobId
            {
                get; init;
            }

            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType
            {
                get; init;
            }

            [JsonPropertyName("classifier_params")]
            [Required]
            public required AgglomerativeClusteringClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            [JsonPropertyName("text_column")]
            [Required]
            public required string TextColumn
            {
                get; init;
            }

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            [JsonPropertyName("vectorizer_params")]
            [Required]
            public required AgglomerativeClusteringVectorizerParamsModel VectorizerParams
            {
                get; init;
            }

            [JsonPropertyName("svd_components")]
            public required int SvdComponents
            {
                get; init;
            }


            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
            {
                get; init;
            }

            public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
            {
                if (TrainBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "train_blob_id must be a valid, non-empty GUID.",
                        [nameof(TrainBlobId)]);
                }

                if (!string.Equals(ClassifierType, "AgglomerativeClustering", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only AgglomerativeClustering is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(TextColumn))
                {
                    yield return new ValidationResult(
                        "text_column must not be empty.",
                        [nameof(TextColumn)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }

            }
        }

        public sealed class AgglomerativeClusteringClassifierParamsModel
        {
            [JsonPropertyName("n_clusters")]
            public required int NClusters
            {
                get; init;
            }
        }

        public sealed class AgglomerativeClusteringVectorizerParamsModel
        {
            [JsonPropertyName("ngram_range")]
            public required List<int> NgramRange
            {
                get; init;
            }

            [JsonPropertyName("min_df")]
            public required int MinDf
            {
                get; init;
            }

            [JsonPropertyName("max_features")]
            public required int MaxFeatures
            {
                get; init;
            }
        }

    }
}
