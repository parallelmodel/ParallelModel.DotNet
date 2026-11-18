using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Preprocessing.Models.Requests
{

    public sealed class LabelBinarizeJobSendRequestModel
        : IParallelModelPreprocessingSendRequest
    {
        [JsonPropertyName("input")]
        [Required]
        public required LabelBinarizeInputModel Input
        {
            get; init;
        }

        [JsonPropertyName("output")]
        [Required]
        public required ParallelModelPreprocessingOutputModel Output
        {
            get; init;
        }

        [JsonPropertyName("request_timeout_seconds")]
        [Range(1, int.MaxValue)]
        public int RequestTimeoutSeconds { get; init; } = 300;

        public sealed class LabelBinarizeInputModel : IValidatableObject
        {
            [JsonPropertyName("input_blob_id")]
            [Required]
            public required Guid InputBlobId
            {
                get; init;
            }

            [JsonPropertyName("preprocessor_type")]
            [Required]
            public required string PreprocessorType
            {
                get; init;
            }

            [JsonPropertyName("preprocessor_params")]
            [Required]
            public required LabelBinarizeParams PreprocessorParams
            {
                get; init;
            }

            // An empty array is valid when binarizing target_column.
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

            [JsonPropertyName("keep_other_columns")]
            public required bool KeepOtherColumns
            {
                get; init;
            }

            [JsonPropertyName("generate_graphs")]
            public required bool GenerateGraphs
            {
                get; init;
            }

            public IEnumerable<ValidationResult> Validate(
                ValidationContext validationContext)
            {
                if (InputBlobId == Guid.Empty)
                {
                    yield return new ValidationResult(
                        "input_blob_id must be a valid, non-empty GUID.",
                        [nameof(InputBlobId)]);
                }

                if (!string.Equals(
                    PreprocessorType,
                    "label_binarize",
                    StringComparison.Ordinal))
                {
                    yield return new ValidationResult(
                        "Only label_binarize is supported.",
                        [nameof(PreprocessorType)]);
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
                        "target_column is required for label_binarize.",
                        [nameof(TargetColumn)]);
                }

                if (FeatureColumns is not null &&
                    FeatureColumns.Any(string.IsNullOrWhiteSpace))
                {
                    yield return new ValidationResult(
                        "feature_columns must contain valid column names.",
                        [nameof(FeatureColumns)]);
                }
            }
        }

        public sealed class LabelBinarizeParams : IValidatableObject
        {
            [JsonPropertyName("classes")]
            [Required]
            [MinLength(2)]
            public required List<int> Classes
            {
                get; init;
            }

            public IEnumerable<ValidationResult> Validate(
                ValidationContext validationContext)
            {
                if (Classes is not null &&
                    Classes.Distinct().Count() != Classes.Count)
                {
                    yield return new ValidationResult(
                        "classes must not contain duplicate values.",
                        [nameof(Classes)]);
                }
            }
        }
    }
}
