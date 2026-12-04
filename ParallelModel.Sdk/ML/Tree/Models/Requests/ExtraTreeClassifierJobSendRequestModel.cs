using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Tree.Models.Requests
{
    public sealed class ExtraTreeClassifierJobSendRequestModel : IParallelModelTreeSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required ExtraTreeClassifierInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelTreeOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class ExtraTreeClassifierInputModel : IValidatableObject
        {
            [JsonPropertyName("train_blob_id")]
            public required Guid TrainBlobId
            {
                get; init;
            }

            [JsonPropertyName("test_blob_id")]
            public required Guid TestBlobId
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
            public required ExtraTreeClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns
            {
                get; init;
            }

            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn
            {
                get; init;
            }

            [JsonPropertyName("tree_artifacts")]
            public required ExtraTreeClassifierTreeArtifactsModel TreeArtifacts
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

                if (TestBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "test_blob_id must be a valid, non-empty GUID.",
                        [nameof(TestBlobId)]);
                }

                if (!string.Equals(ClassifierType, "ExtraTreeClassifier", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only ExtraTreeClassifier is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }

                if (string.IsNullOrWhiteSpace(TargetColumn))
                {
                    yield return new ValidationResult(
                        "target_column must not be empty.",
                        [nameof(TargetColumn)]);
                }
            }
        }

        public sealed class ExtraTreeClassifierParamsModel
        {
            [JsonPropertyName("criterion")]
            [Required]
            public required string Criterion
            {
                get; init;
            }

            [JsonPropertyName("splitter")]
            [Required]
            public required string Splitter
            {
                get; init;
            }

            [JsonPropertyName("max_features")]
            [Required]
            public required string MaxFeatures
            {
                get; init;
            }

            [JsonPropertyName("random_state")]
            public required int RandomState
            {
                get; init;
            }
        }

        public sealed class ExtraTreeClassifierTreeArtifactsModel
        {
            [JsonPropertyName("plot_max_depth")]
            public required int PlotMaxDepth
            {
                get; init;
            }

            [JsonPropertyName("text_max_depth")]
            public required int TextMaxDepth
            {
                get; init;
            }

            [JsonPropertyName("dot_max_depth")]
            public required int? DotMaxDepth
            {
                get; init;
            }

            [JsonPropertyName("precision")]
            public required int Precision
            {
                get; init;
            }

            [JsonPropertyName("filled")]
            public required bool Filled
            {
                get; init;
            }

            [JsonPropertyName("rounded")]
            public required bool Rounded
            {
                get; init;
            }

            [JsonPropertyName("node_ids")]
            public required bool NodeIds
            {
                get; init;
            }

            [JsonPropertyName("proportion")]
            public required bool Proportion
            {
                get; init;
            }

            [JsonPropertyName("fontsize")]
            public required int Fontsize
            {
                get; init;
            }
        }
    }
}
