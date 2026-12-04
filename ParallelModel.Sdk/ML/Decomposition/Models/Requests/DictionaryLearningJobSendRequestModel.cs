using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Decomposition.Models.Requests
{
    /// <summary>Represents the submission request for a DictionaryLearning job.</summary>
    public sealed class DictionaryLearningJobSendRequestModel : IParallelModelDecompositionSendRequest
    {
        /// <summary>Gets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required DictionaryLearningInputModel Input { get; init; }

        /// <summary>Gets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelDecompositionOutputModel Output { get; init; }

        /// <summary>Gets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for DictionaryLearning.</summary>
        public sealed class DictionaryLearningInputModel : IValidatableObject
        {
            /// <summary>Gets the identifier of the blob containing the input data.</summary>
            [JsonPropertyName("input_blob_id")]
            [Required]
            public required Guid InputBlobId { get; init; }

            /// <summary>Gets the identifier of the estimator or algorithm to execute.</summary>
            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType { get; init; }

            /// <summary>Gets the algorithm-specific estimator parameters.</summary>
            [JsonPropertyName("classifier_params")]
            [Required]
            public required DictionaryLearningClassifierParamsModel ClassifierParams { get; init; }

            /// <summary>Gets the name of the column containing input text.</summary>
            [JsonPropertyName("text_column")]
            [Required]
            public required string TextColumn { get; init; }

            /// <summary>Gets the format of the input or reported dataset file.</summary>
            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat { get; init; }

            /// <summary>Gets the parameters for converting text into numerical features.</summary>
            [JsonPropertyName("vectorizer_params")]
            [Required]
            public required DictionaryLearningVectorizerParamsModel VectorizerParams { get; init; }

            /// <summary>Gets the evaluation configuration or data associated with the job.</summary>
            [JsonPropertyName("evaluation")]
            [Required]
            public required DictionaryLearningEvaluationModel Evaluation { get; init; }

            /// <summary>Gets the whether graph or plot generation is requested.</summary>
            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs { get; init; }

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

                if (!string.Equals(ClassifierType, "DictionaryLearning", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only DictionaryLearning is supported.",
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

        /// <summary>Contains the algorithm-specific estimator parameters for DictionaryLearning.</summary>
        public sealed class DictionaryLearningClassifierParamsModel
        {
            /// <summary>Gets the number of components to generate or retain.</summary>
            [JsonPropertyName("n_components")]
            public required int NComponents { get; init; }

            /// <summary>Gets the regularization parameter for the selected estimator.</summary>
            [JsonPropertyName("alpha")]
            public required double Alpha { get; init; }

            /// <summary>Gets the maximum number of iterations.</summary>
            [JsonPropertyName("max_iter")]
            public required int MaxIter { get; init; }
        }

        /// <summary>Contains text vectorization parameters for DictionaryLearning.</summary>
        public sealed class DictionaryLearningVectorizerParamsModel
        {
            /// <summary>Gets the lower and upper bounds of the token n-gram range.</summary>
            [JsonPropertyName("ngram_range")]
            public required List<int> NgramRange { get; init; }

            /// <summary>Gets the maximum number of vocabulary features retained by the text vectorizer.</summary>
            [JsonPropertyName("max_features")]
            public required int MaxFeatures { get; init; }

            /// <summary>Gets the minimum document frequency for vocabulary terms.</summary>
            [JsonPropertyName("min_df")]
            public required int MinDf { get; init; }
        }

        /// <summary>Contains evaluation settings for DictionaryLearning.</summary>
        public sealed class DictionaryLearningEvaluationModel
        {
            /// <summary>Gets the size or proportion of the test partition as specified by the value.</summary>
            [JsonPropertyName("test_size")]
            public required double TestSize { get; init; }

            /// <summary>Gets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            public required int RandomState { get; init; }

            /// <summary>Gets the whether data is shuffled.</summary>
            [JsonPropertyName("shuffle")]
            public required bool Shuffle { get; init; }
        }
    }
}
