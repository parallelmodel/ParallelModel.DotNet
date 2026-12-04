using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureExtraction.Models.Requests
{
    /// <summary>Represents the submission request for a TfidfVectorizer job.</summary>
    public sealed class TfidfVectorizerJobSendRequestModel : IParallelModelFeatureExtractionSendRequest
    {
        /// <summary>Gets or sets the input data and algorithm configuration for the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required TfidfVectorizerInputModel Input
        {
            get; init;
        }

        /// <summary>Gets or sets the requested output artifact metadata.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelFeatureExtractionOutputModel Output
        {
            get; init;
        }

        /// <summary>Gets or sets the requested job timeout in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for TfidfVectorizer.</summary>
        public sealed class TfidfVectorizerInputModel : IValidatableObject
        {
            /// <summary>Gets or sets the identifier of the blob containing the input data.</summary>
            [JsonPropertyName("input_blob_id")]
            [Required]
            public required Guid InputBlobId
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
            [Required]
            public required TfidfVectorizerClassifierParamsModel ClassifierParams
            {
                get; init;
            }

            /// <summary>Gets or sets the name of the column containing input text.</summary>
            [JsonPropertyName("text_column")]
            [Required]
            public required string TextColumn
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

            /// <summary>Gets or sets the evaluation configuration or data associated with the job.</summary>
            [JsonPropertyName("evaluation")]
            [Required]
            public required TfidfVectorizerEvaluationModel Evaluation
            {
                get; init;
            }

            /// <summary>Gets or sets whether graph or plot generation is requested.</summary>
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
                if (InputBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "input_blob_id must be a valid, non-empty GUID.",
                        [nameof(InputBlobId)]);
                }

                if (!string.Equals(ClassifierType, "TfidfVectorizer", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only TfidfVectorizer is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }

                if (string.IsNullOrWhiteSpace(TextColumn))
                {
                    yield return new ValidationResult(
                        "text_column must not be empty.",
                        [nameof(TextColumn)]);
                }
            }
        }

        /// <summary>Contains the algorithm parameters for TfidfVectorizerClassifier.</summary>
        public sealed class TfidfVectorizerClassifierParamsModel
        {
            /// <summary>Gets or sets the lower and upper bounds of the n-gram sizes to extract.</summary>
            [JsonPropertyName("ngram_range")]
            [Required]
            public required List<int> NgramRange
            {
                get; init;
            }

            /// <summary>Gets or sets whether logarithmic term-frequency scaling is applied.</summary>
            [JsonPropertyName("sublinear_tf")]
            public required bool SublinearTf
            {
                get; init;
            }

            /// <summary>Gets or sets the normalization method applied to the feature vectors.</summary>
            [JsonPropertyName("norm")]
            [Required]
            public required string Norm
            {
                get; init;
            }
        }

        /// <summary>Contains evaluation settings for TfidfVectorizer.</summary>
        public sealed class TfidfVectorizerEvaluationModel
        {
            /// <summary>Gets or sets the size or proportion of the test partition as specified by the value.</summary>
            [JsonPropertyName("test_size")]
            public required double TestSize
            {
                get; init;
            }

            /// <summary>Gets or sets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            public required int RandomState
            {
                get; init;
            }

            /// <summary>Gets or sets whether data is shuffled.</summary>
            [JsonPropertyName("shuffle")]
            public required bool Shuffle
            {
                get; init;
            }
        }

    }
}
