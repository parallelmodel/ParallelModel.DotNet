using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Requests
{
    /// <summary>Represents the submission request for an OPTICS job.</summary>
    public sealed class OPTICSJobSendRequestModel : IParallelModelClusterSendRequest
    {
        /// <summary>Gets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required OPTICSInputModel Input
        {
            get; init;
        }

        /// <summary>Gets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelClusterOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for OPTICS.</summary>
        public sealed class OPTICSInputModel : IValidatableObject
        {
            /// <summary>Gets the identifier of the blob containing training data.</summary>
            [JsonPropertyName("train_blob_id")]
            [Required]
            public required Guid TrainBlobId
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
            public required OPTICSClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            /// <summary>Gets the name of the column containing input text.</summary>
            [JsonPropertyName("text_column")]
            [Required]
            public required string TextColumn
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

            /// <summary>Gets the parameters for converting text into numerical features.</summary>
            [JsonPropertyName("vectorizer_params")]
            [Required]
            public required OPTICSVectorizerParamsModel VectorizerParams
            {
                get; init;
            }

            /// <summary>Gets the number of components retained by singular value decomposition.</summary>
            [JsonPropertyName("svd_components")]
            public required int SvdComponents
            {
                get; init;
            }


            /// <summary>Gets the whether graph or plot generation is requested.</summary>
            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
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

                if (!string.Equals(ClassifierType, "OPTICS", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only OPTICS is supported.",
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

        /// <summary>Contains the algorithm-specific estimator parameters for OPTICS.</summary>
        public sealed class OPTICSClassifierParamsModel
        {
            /// <summary>Gets the minimum sample count used by the clustering algorithm.</summary>
            [JsonPropertyName("min_samples")]
            public required int MinSamples
            {
                get; init;
            }

            /// <summary>Gets the minimum size of a cluster.</summary>
            [JsonPropertyName("min_cluster_size")]
            public required int MinClusterSize
            {
                get; init;
            }

            /// <summary>Gets the steepness threshold used by OPTICS cluster extraction.</summary>
            [JsonPropertyName("xi")]
            public required double Xi
            {
                get; init;
            }
        }

        /// <summary>Contains text vectorization parameters for OPTICS.</summary>
        public sealed class OPTICSVectorizerParamsModel
        {
            /// <summary>Gets the lower and upper bounds of the token n-gram range.</summary>
            [JsonPropertyName("ngram_range")]
            public required List<int> NgramRange
            {
                get; init;
            }

            /// <summary>Gets the minimum document frequency for vocabulary terms.</summary>
            [JsonPropertyName("min_df")]
            public required int MinDf
            {
                get; init;
            }

            /// <summary>Gets the maximum number of vocabulary features retained by the text vectorizer.</summary>
            [JsonPropertyName("max_features")]
            public required int MaxFeatures
            {
                get; init;
            }
        }

    }
}
