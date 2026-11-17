using ParallelModel.Sdk.Exceptions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

public sealed class ParallelModelDatasetResultResponseModel
{
    [JsonPropertyName("jobId")]
    public Guid JobId
    {
        get; set;
    }

    [JsonPropertyName("execution")]
    public ExecutionModel? Execution
    {
        get; set;
    }

    [JsonPropertyName("package_type")]
    public string? PackageType
    {
        get; set;
    }

    [JsonPropertyName("algorithm_type")]
    public string? AlgorithmType
    {
        get; set;
    }

    [JsonPropertyName("stats")]
    public StatsModel? Stats
    {
        get; set;
    }

    [JsonPropertyName("effective_params")]
    public Dictionary<string, JsonElement>? EffectiveParams
    {
        get; set;
    }

    [JsonPropertyName("metadata")]
    public MetadataModel? Metadata
    {
        get; set;
    }

    [JsonPropertyName("warnings")]
    public List<JsonElement>? Warnings
    {
        get; set;
    }

    [JsonPropertyName("runtime")]
    public RuntimeModel? Runtime
    {
        get; set;
    }

    [JsonPropertyName("artifact_format")]
    public string? ArtifactFormat
    {
        get; set;
    }

    [JsonPropertyName("artifact_archive")]
    public string? ArtifactArchive
    {
        get; set;
    }

    [JsonPropertyName("artifact_files")]
    public List<string>? ArtifactFiles
    {
        get; set;
    }

    public static ParallelModelDatasetResultResponseModel FromJson(string json)
    {
        try
        {
            ParallelModelDatasetResultResponseModel result =
                JsonSerializer.Deserialize<ParallelModelDatasetResultResponseModel>(json)
                ?? throw new JsonException("Dataset result response must be a JSON object.");
            if (result.JobId == Guid.Empty ||
                string.IsNullOrWhiteSpace(result.AlgorithmType) || result.Stats is null)
            {
                throw new JsonException(
                    "Dataset result response is missing jobId, algorithm_type or stats.");
            }
            return result;
        }
        catch (JsonException ex)
        {
            throw new ParallelModelResponseDecodeException(
                "Unable to decode dataset result response.", ex);
        }
    }

    public sealed class ExecutionModel
    {
        [JsonPropertyName("executionName")]
        public string? ExecutionName
        {
            get; set;
        }

        [JsonPropertyName("jobName")]
        public string? JobName
        {
            get; set;
        }

        [JsonPropertyName("container")]
        public ContainerModel? Container
        {
            get; set;
        }
    }

    public sealed class ContainerModel
    {
        [JsonPropertyName("hostname")]
        public string? Hostname
        {
            get; set;
        }

        [JsonPropertyName("replicaName")]
        public string? ReplicaName
        {
            get; set;
        }

        [JsonPropertyName("processId")]
        public int? ProcessId
        {
            get; set;
        }
    }

    public sealed class StatsModel
    {
        [JsonPropertyName("row_count")]
        public int? RowCount
        {
            get; set;
        }

        [JsonPropertyName("column_count")]
        public int? ColumnCount
        {
            get; set;
        }

        [JsonPropertyName("feature_count")]
        public int? FeatureCount
        {
            get; set;
        }

        [JsonPropertyName("target_count")]
        public int? TargetCount
        {
            get; set;
        }

        [JsonPropertyName("feature_columns")]
        public List<string>? FeatureColumns
        {
            get; set;
        }

        [JsonPropertyName("target_columns")]
        public List<string>? TargetColumns
        {
            get; set;
        }

        [JsonPropertyName("missing_cell_count")]
        public int? MissingCellCount
        {
            get; set;
        }

        [JsonPropertyName("file_format")]
        public string? FileFormat
        {
            get; set;
        }

        [JsonPropertyName("task_type")]
        public string? TaskType
        {
            get; set;
        }

        [JsonPropertyName("source_kind")]
        public string? SourceKind
        {
            get; set;
        }
    }

    public sealed class MetadataModel
    {
        [JsonPropertyName("dataset_name")]
        public string? DatasetName
        {
            get; set;
        }

        [JsonPropertyName("sklearn_version")]
        public string? SklearnVersion
        {
            get; set;
        }

        [JsonPropertyName("description_excerpt")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? DescriptionExcerpt
        {
            get; set;
        }

        [JsonPropertyName("target_names")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? TargetNames
        {
            get; set;
        }

        [JsonPropertyName("storage")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Storage
        {
            get; set;
        }

        [JsonPropertyName("nonzero_count")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? NonzeroCount
        {
            get; set;
        }

        [JsonPropertyName("matrix_shape")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<int>? MatrixShape
        {
            get; set;
        }
    }

    public sealed class RuntimeModel
    {
        [JsonPropertyName("captured_at_utc")]
        public DateTimeOffset? CapturedAtUtc
        {
            get; set;
        }

        [JsonPropertyName("python")]
        public PythonModel? Python
        {
            get; set;
        }

        [JsonPropertyName("packages")]
        public Dictionary<string, string>? Packages
        {
            get; set;
        }

        [JsonPropertyName("environment")]
        public EnvironmentModel? Environment
        {
            get; set;
        }
    }

    public sealed class PythonModel
    {
        [JsonPropertyName("version")]
        public string? Version
        {
            get; set;
        }

        [JsonPropertyName("implementation")]
        public string? Implementation
        {
            get; set;
        }
    }

    public sealed class EnvironmentModel
    {
        [JsonPropertyName("os")]
        public string? Os
        {
            get; set;
        }

        [JsonPropertyName("os_release")]
        public string? OsRelease
        {
            get; set;
        }

        [JsonPropertyName("architecture")]
        public string? Architecture
        {
            get; set;
        }

        [JsonPropertyName("region")]
        public string? Region
        {
            get; set;
        }
    }
}
