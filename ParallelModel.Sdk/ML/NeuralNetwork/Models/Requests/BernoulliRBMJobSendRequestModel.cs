using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.NeuralNetwork.Models.Requests
{

    public sealed class BernoulliRBMJobSendRequestModel : IParallelModelNeuralNetworkSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required BernoulliRBMInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelNeuralNetworkOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class BernoulliRBMInputModel : IValidatableObject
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
            [Required]
            public required BernoulliRBMParamsModel ClassifierParams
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

                if (!string.Equals(ClassifierType, "BernoulliRBM", StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only BernoulliRBM is supported.",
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

        public sealed class BernoulliRBMParamsModel
        {
            [JsonPropertyName("n_components")]
            public required int NComponents
            {
                get; init;
            }

            [JsonPropertyName("learning_rate")]
            public required double LearningRate
            {
                get; init;
            }

            [JsonPropertyName("batch_size")]
            public required int BatchSize
            {
                get; init;
            }

            [JsonPropertyName("n_iter")]
            public required int NIter
            {
                get; init;
            }

            [JsonPropertyName("random_state")]
            public required int RandomState
            {
                get; init;
            }
        }

    }
}
