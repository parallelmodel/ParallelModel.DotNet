using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.FeatureExtraction.Models.Requests
{
    /// <summary>Represents the submission request for a CountVectorizer job.</summary>
    public sealed class CountVectorizerJobSendRequestModel : IParallelModelFeatureExtractionSendRequest
    {
        /// <summary>Gets or sets the input data and algorithm configuration for the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required CountVectorizerInputModel Input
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

        /// <summary>Contains the input data and algorithm configuration for CountVectorizer.</summary>
        public sealed class CountVectorizerInputModel : IValidatableObject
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
            public required CountVectorizerClassifierParamsModel ClassifierParams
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
            public required CountVectorizerEvaluationModel Evaluation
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

                if (!string.Equals(ClassifierType, "CountVectorizer", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only CountVectorizer is supported.",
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

        /// <summary>Contains the algorithm parameters for CountVectorizerClassifier.</summary>
        public sealed class CountVectorizerClassifierParamsModel
        {
            /// <summary>Gets or sets the lower and upper bounds of the n-gram sizes to extract.</summary>
            [JsonPropertyName("ngram_range")]
            [Required]
            public required List<int> NgramRange
            {
                get; init;
            }

            /// <summary>Gets or sets the minimum document frequency for retaining a term.</summary>
            [JsonPropertyName("min_df")]
            public required int MinDf
            {
                get; init;
            }

            /// <summary>Gets or sets whether text is converted to lowercase before tokenization.</summary>
            [JsonPropertyName("lowercase")]
            public required bool Lowercase
            {
                get; init;
            }
        }

        /// <summary>Contains evaluation settings for CountVectorizer.</summary>
        public sealed class CountVectorizerEvaluationModel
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
