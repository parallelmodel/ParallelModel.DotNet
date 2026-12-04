using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Cluster.Models.Requests
{
    /// <summary>Represents the submission request for an AffinityPropagation job.</summary>
    public sealed class AffinityPropagationJobSendRequestModel : IParallelModelClusterSendRequest
    {
        /// <summary>Gets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required AffinityPropagationInputModel Input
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

        /// <summary>Contains the input data and algorithm configuration for AffinityPropagation.</summary>
        public sealed class AffinityPropagationInputModel : IValidatableObject
        {
            /// <summary>Gets the identifier of the blob containing training data.</summary>
            [JsonPropertyName("train_blob_id")]
            [Required]
            public required Guid TrainBlobId
            {
                get; init;
            }

            /// <summary>Gets the identifier of the blob containing test data.</summary>
            [JsonPropertyName("test_blob_id")]
            [Required]
            public required Guid TestBlobId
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
            public required AffinityPropagationClassifierParamsModel ClassifierParams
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
            public required AffinityPropagationVectorizerParamsModel VectorizerParams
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

                if (TestBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "test_blob_id must be a valid, non-empty GUID.",
                        [nameof(TestBlobId)]);
                }

                if (!string.Equals(ClassifierType, "AffinityPropagation", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only AffinityPropagation is supported.",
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

        /// <summary>Contains the algorithm-specific estimator parameters for AffinityPropagation.</summary>
        public sealed class AffinityPropagationClassifierParamsModel
        {
            /// <summary>Gets the damping factor used by affinity propagation.</summary>
            [JsonPropertyName("damping")]
            public required double Damping
            {
                get; init;
            }

            /// <summary>Gets the maximum number of iterations.</summary>
            [JsonPropertyName("max_iter")]
            public required int MaxIter
            {
                get; init;
            }
        }

        /// <summary>Contains text vectorization parameters for AffinityPropagation.</summary>
        public sealed class AffinityPropagationVectorizerParamsModel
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
