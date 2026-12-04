using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Ensemble.Models.Requests
{
    /// <summary>Represents the submission request for a HistGradientBoostingClassifier job.</summary>
    public sealed class HistGradientBoostingClassifierJobSendRequestModel : IParallelModelEnsembleSendRequest
    {
        /// <summary>Gets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required HistGradientBoostingClassifierInputModel Input
        {
            get; init;
        }

        /// <summary>Gets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelEnsembleOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 1800;

        /// <summary>Contains the input data and algorithm configuration for HistGradientBoostingClassifier.</summary>
        public sealed class HistGradientBoostingClassifierInputModel : IValidatableObject
        {
            /// <summary>Gets the identifier of the blob containing training data.</summary>
            [JsonPropertyName("train_blob_id")]
            public required Guid TrainBlobId
            {
                get; init;
            }

            /// <summary>Gets the identifier of the blob containing test data.</summary>
            [JsonPropertyName("test_blob_id")]
            public required Guid TestBlobId
            {
                get; init;
            }

            /// <summary>Gets the format of the input or reported dataset file.</summary>
            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat
            {
                get; init;
            }

            /// <summary>Gets the data type designation supplied to the job.</summary>
            [JsonPropertyName("data_type")]
            [Required]
            public required string DataType
            {
                get; init;
            }

            /// <summary>Gets the names of columns used as input features.</summary>
            [JsonPropertyName("feature_columns")]
            [Required]
            [MinLength(1)]
            public required List<string> FeatureColumns
            {
                get; init;
            }

            /// <summary>Gets the identifier of the estimator or algorithm to execute.</summary>
            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType
            {
                get; init;
            }

            /// <summary>Gets the algorithm-specific estimator parameters.</summary>
            [JsonPropertyName("classifier_params")]
            [Required]
            public required HistGradientBoostingClassifierClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            /// <summary>Gets the whether graph or plot generation is requested.</summary>
            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
            {
                get; init;
            }

            /// <summary>Gets the name of the target column used for supervised learning.</summary>
            [JsonPropertyName("target_column")]
            [Required]
            public required string TargetColumn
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

                if (!string.Equals(ClassifierType, "HistGradientBoostingClassifier", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only HistGradientBoostingClassifier is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }

                if (FeatureColumns is not null && FeatureColumns.Any(string.IsNullOrWhiteSpace))
                {
                    yield return new ValidationResult(
                        "feature_columns must contain valid column names.",
                        [nameof(FeatureColumns)]);
                }

                if (string.IsNullOrWhiteSpace(TargetColumn))
                {
                    yield return new ValidationResult(
                        "target_column must not be empty.",
                        [nameof(TargetColumn)]);
                }
            }
        }

        /// <summary>Contains the algorithm-specific estimator parameters for HistGradientBoostingClassifier.</summary>
        public sealed class HistGradientBoostingClassifierClassifierParamsModel
        {
            /// <summary>Gets the maximum number of iterations.</summary>
            [JsonPropertyName("max_iter")]
            public required int MaxIter
            {
                get; init;
            }

            /// <summary>Gets the learning rate used by the estimator.</summary>
            [JsonPropertyName("learning_rate")]
            public required double LearningRate
            {
                get; init;
            }

            /// <summary>Gets the maximum number of leaf nodes in a tree.</summary>
            [JsonPropertyName("max_leaf_nodes")]
            public required int MaxLeafNodes
            {
                get; init;
            }

            /// <summary>Gets the maximum number of bins used by histogram-based boosting.</summary>
            [JsonPropertyName("max_bins")]
            public required int MaxBins
            {
                get; init;
            }

            /// <summary>Gets the whether early stopping is enabled.</summary>
            [JsonPropertyName("early_stopping")]
            public required bool EarlyStopping
            {
                get; init;
            }
        }

    }
}
