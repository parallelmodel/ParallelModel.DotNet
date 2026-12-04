using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.RandomProjection.Models.Requests
{
    /// <summary>Represents the submission request for a SparseRandomProjection job.</summary>
    public sealed class SparseRandomProjectionJobSendRequestModel : IParallelModelRandomProjectionSendRequest
    {
        /// <summary>Gets or sets the input configuration associated with the job.</summary>
        [JsonPropertyName("input")]
        [Required]
        public required SparseRandomProjectionInputModel Input { get; init; }

        /// <summary>Gets or sets the output configuration or published output metadata associated with the job.</summary>
        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelRandomProjectionOutputModel Output { get; init; }

        /// <summary>Gets or sets the requested job timeout, in seconds.</summary>
        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        /// <summary>Contains the input data and algorithm configuration for SparseRandomProjection.</summary>
        public sealed class SparseRandomProjectionInputModel : IValidatableObject
        {
            /// <summary>Gets or sets the identifier of the blob containing the input data.</summary>
            [JsonPropertyName("input_blob_id")]
            [Required]
            public required Guid InputBlobId { get; init; }

            /// <summary>Gets or sets the identifier of the estimator or algorithm to execute.</summary>
            [JsonPropertyName("classifier_type")]
            [Required]
            public required string ClassifierType { get; init; }

            /// <summary>Gets or sets the algorithm-specific estimator parameters.</summary>
            [JsonPropertyName("classifier_params")]
            [Required]
            public required SparseRandomProjectionParamsModel ClassifierParams { get; init; }

            /// <summary>Gets or sets the data type designation supplied to the job.</summary>
            [JsonPropertyName("data_type")]
            [Required]
            public required string DataType { get; init; }

            /// <summary>Gets or sets the names of columns used as input features.</summary>
            [JsonPropertyName("feature_columns")]
            [Required]
            public required List<string> FeatureColumns { get; init; }

            /// <summary>Gets or sets the format of the input or reported dataset file.</summary>
            [JsonPropertyName("file_format")]
            [Required]
            public required string FileFormat { get; init; }

            /// <summary>Gets or sets the evaluation configuration or data associated with the job.</summary>
            [JsonPropertyName("evaluation")]
            [Required]
            public required SparseRandomProjectionEvaluationModel Evaluation { get; init; }

            /// <summary>Gets or sets whether graph or plot generation is requested.</summary>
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

                if (!string.Equals(ClassifierType, "SparseRandomProjection", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only SparseRandomProjection is supported.",
                        [nameof(ClassifierType)]);
                }

                if (string.IsNullOrWhiteSpace(FileFormat))
                {
                    yield return new ValidationResult(
                        "file_format must not be empty.",
                        [nameof(FileFormat)]);
                }
            }
        }

        /// <summary>Contains the algorithm parameters for SparseRandomProjection.</summary>
        public sealed class SparseRandomProjectionParamsModel
        {
            /// <summary>Gets or sets the number of components to generate or retain.</summary>
            [JsonPropertyName("n_components")]
            public required JsonElement NComponents { get; init; }

            /// <summary>Gets or sets the neighborhood distance threshold used by DBSCAN.</summary>
            [JsonPropertyName("eps")]
            public required double Eps { get; init; }

            /// <summary>Gets or sets the density of nonzero entries in the random projection matrix.</summary>
            [JsonPropertyName("density")]
            [Required]
            public required string Density { get; init; }

            /// <summary>Gets or sets whether dense output is requested.</summary>
            [JsonPropertyName("dense_output")]
            public required bool DenseOutput { get; init; }

            /// <summary>Gets or sets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            public required int RandomState { get; init; }
        }

        /// <summary>Contains evaluation settings for SparseRandomProjection.</summary>
        public sealed class SparseRandomProjectionEvaluationModel
        {
            /// <summary>Gets or sets the size or proportion of the test partition as specified by the value.</summary>
            [JsonPropertyName("test_size")]
            public required double TestSize { get; init; }

            /// <summary>Gets or sets the random state used to control randomized operations.</summary>
            [JsonPropertyName("random_state")]
            public required int RandomState { get; init; }

            /// <summary>Gets or sets whether data is shuffled.</summary>
            [JsonPropertyName("shuffle")]
            public required bool Shuffle { get; init; }
        }
    }
}
