using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Tree.Models.Requests
{
    /// <summary>Represents the submission request for an ExtraTreeClassifier job.</summary>
    public sealed class ExtraTreeClassifierJobSendRequestModel : IParallelModelTreeSendRequest
    {
        /// <summary>Gets or sets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required ExtraTreeClassifierInputModel Input
        {
            get; init;
        }

        /// <summary>Gets or sets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelTreeOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets or sets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for ExtraTreeClassifier.</summary>
        public sealed class ExtraTreeClassifierInputModel : IValidatableObject
        {
            /// <summary>Gets or sets the identifier of the blob containing training data.</summary>
            [JsonPropertyName("train_blob_id")]
            public required Guid TrainBlobId
            {
                get; init;
            }

            /// <summary>Gets or sets the identifier of the blob containing test data.</summary>
            [JsonPropertyName("test_blob_id")]
            public required Guid TestBlobId
            {
                get; init;
            }

            /// <summary>Gets or sets the identifier of the estimator or algorithm to execute.</summary>
            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType
            {
                get; init;
            }

            /// <summary>Gets or sets the algorithm-specific estimator parameters.</summary>
            [JsonPropertyName("classifier_params")]
            public required ExtraTreeClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            /// <summary>Gets or sets the names of columns used as input features.</summary>
            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns
            {
                get; init;
            }

            /// <summary>Gets or sets the format of the input or reported dataset file.</summary>
            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            /// <summary>Gets or sets the name of the target column used for supervised learning.</summary>
            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn
            {
                get; init;
            }

            /// <summary>Gets or sets the configuration of generated tree representations.</summary>
            [JsonPropertyName("tree_artifacts")]
            public required ExtraTreeClassifierTreeArtifactsModel TreeArtifacts
            {
                get; init;
            }

            /// <summary>Checks the input configuration for validation errors.</summary>
            /// <param name="validationContext">The context in which validation is performed.</param>
            /// <returns>The validation errors identified in the input configuration.</returns>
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

        /// <summary>Contains the algorithm parameters for ExtraTreeClassifier.</summary>
        public sealed class ExtraTreeClassifierParamsModel
        {
            /// <summary>Gets or sets the function used to measure the quality of a tree split.</summary>
            [JsonPropertyName("criterion")]
            [Required]
            public required string Criterion
            {
                get; init;
            }

            /// <summary>Gets or sets the strategy used to choose a tree split.</summary>
            [JsonPropertyName("splitter")]
            [Required]
            public required string Splitter
            {
                get; init;
            }

            /// <summary>Gets or sets the maximum number of features used by the configured algorithm.</summary>
            [JsonPropertyName("max_features")]
            [Required]
            public required string MaxFeatures
            {
                get; init;
            }

            /// <summary>Gets or sets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            public required int RandomState
            {
                get; init;
            }
        }

        /// <summary>Contains the tree visualization and export settings for ExtraTreeClassifier.</summary>
        public sealed class ExtraTreeClassifierTreeArtifactsModel
        {
            /// <summary>Gets or sets the maximum depth displayed in the plotted tree.</summary>
            [JsonPropertyName("plot_max_depth")]
            public required int PlotMaxDepth
            {
                get; init;
            }

            /// <summary>Gets or sets the maximum depth included in the text tree representation.</summary>
            [JsonPropertyName("text_max_depth")]
            public required int TextMaxDepth
            {
                get; init;
            }

            /// <summary>Gets or sets the maximum depth displayed in the DOT tree representation.</summary>
            [JsonPropertyName("dot_max_depth")]
            public required int? DotMaxDepth
            {
                get; init;
            }

            /// <summary>Gets or sets the numerical precision used in tree representations.</summary>
            [JsonPropertyName("precision")]
            public required int Precision
            {
                get; init;
            }

            /// <summary>Gets or sets whether tree visualization nodes are filled with color.</summary>
            [JsonPropertyName("filled")]
            public required bool Filled
            {
                get; init;
            }

            /// <summary>Gets or sets whether rounded boxes are used in tree visualizations.</summary>
            [JsonPropertyName("rounded")]
            public required bool Rounded
            {
                get; init;
            }

            /// <summary>Gets or sets whether node identifiers appear in tree visualizations.</summary>
            [JsonPropertyName("node_ids")]
            public required bool NodeIds
            {
                get; init;
            }

            /// <summary>Gets or sets whether tree visualization values are displayed as proportions.</summary>
            [JsonPropertyName("proportion")]
            public required bool Proportion
            {
                get; init;
            }

            /// <summary>Gets or sets the font size used in tree visualizations.</summary>
            [JsonPropertyName("fontsize")]
            public required int Fontsize
            {
                get; init;
            }
        }
    }
}
