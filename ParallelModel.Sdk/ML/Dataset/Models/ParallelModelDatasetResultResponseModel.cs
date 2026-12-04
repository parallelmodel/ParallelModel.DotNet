using ParallelModel.Sdk.Exceptions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.Dataset.Models;

/// <summary>Contains the reported result of a ParallelModel dataset job.</summary>
public sealed class ParallelModelDatasetResultResponseModel
{
    /// <summary>Gets or sets the identifier of the job.</summary>
    [JsonPropertyName("jobId")]
    public Guid JobId
    {
        get; set;
    }

    /// <summary>Gets or sets the execution metadata reported in the result.</summary>
    [JsonPropertyName("execution")]
    public ExecutionModel? Execution
    {
        get; set;
    }

    /// <summary>Gets or sets the identifier of the dataset package or library.</summary>
    [JsonPropertyName("package_type")]
    public string? PackageType
    {
        get; set;
    }

    /// <summary>Gets or sets the identifier of the dataset algorithm.</summary>
    [JsonPropertyName("algorithm_type")]
    public string? AlgorithmType
    {
        get; set;
    }

    /// <summary>Gets or sets the dataset statistics reported in the result.</summary>
    [JsonPropertyName("stats")]
    public StatsModel? Stats
    {
        get; set;
    }

    /// <summary>Gets or sets the effective algorithm parameters reported in the result.</summary>
    [JsonPropertyName("effective_params")]
    public Dictionary<string, JsonElement>? EffectiveParams
    {
        get; set;
    }

    /// <summary>Gets or sets the additional dataset metadata reported in the result.</summary>
    [JsonPropertyName("metadata")]
    public MetadataModel? Metadata
    {
        get; set;
    }

    /// <summary>Gets or sets the warnings reported in the job result.</summary>
    [JsonPropertyName("warnings")]
    public List<JsonElement>? Warnings
    {
        get; set;
    }

    /// <summary>Gets or sets the runtime information reported in the result.</summary>
    [JsonPropertyName("runtime")]
    public RuntimeModel? Runtime
    {
        get; set;
    }

    /// <summary>Gets or sets the format of the generated artifacts.</summary>
    [JsonPropertyName("artifact_format")]
    public string? ArtifactFormat
    {
        get; set;
    }

    /// <summary>Gets or sets the name or path of the generated artifact archive.</summary>
    [JsonPropertyName("artifact_archive")]
    public string? ArtifactArchive
    {
        get; set;
    }

    /// <summary>Gets or sets the files reported in the artifact manifest.</summary>
    [JsonPropertyName("artifact_files")]
    public List<string>? ArtifactFiles
    {
        get; set;
    }

    /// <summary>Parses the JSON payload into the declared response model.</summary>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The parsed payload represented by the declared return type.</returns>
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

    /// <summary>Contains information about the job execution.</summary>
    public sealed class ExecutionModel
    {
        /// <summary>Gets or sets the name of the job execution.</summary>
        [JsonPropertyName("executionName")]
        public string? ExecutionName
        {
            get; set;
        }

        /// <summary>Gets or sets the name of the job.</summary>
        [JsonPropertyName("jobName")]
        public string? JobName
        {
            get; set;
        }

        /// <summary>Gets or sets the container information reported for the execution.</summary>
        [JsonPropertyName("container")]
        public ContainerModel? Container
        {
            get; set;
        }
    }

    /// <summary>Contains execution container metadata.</summary>
    public sealed class ContainerModel
    {
        /// <summary>Gets or sets the hostname reported by the execution container.</summary>
        [JsonPropertyName("hostname")]
        public string? Hostname
        {
            get; set;
        }

        /// <summary>Gets or sets the replica name reported by the execution container.</summary>
        [JsonPropertyName("replicaName")]
        public string? ReplicaName
        {
            get; set;
        }

        /// <summary>Gets or sets the process identifier reported by the execution container.</summary>
        [JsonPropertyName("processId")]
        public int? ProcessId
        {
            get; set;
        }
    }

    /// <summary>Contains dataset statistics reported in the result.</summary>
    public sealed class StatsModel
    {
        /// <summary>Gets or sets the number of dataset rows.</summary>
        [JsonPropertyName("row_count")]
        public int? RowCount
        {
            get; set;
        }

        /// <summary>Gets or sets the number of dataset columns.</summary>
        [JsonPropertyName("column_count")]
        public int? ColumnCount
        {
            get; set;
        }

        /// <summary>Gets or sets the number of feature columns.</summary>
        [JsonPropertyName("feature_count")]
        public int? FeatureCount
        {
            get; set;
        }

        /// <summary>Gets or sets the number of target columns.</summary>
        [JsonPropertyName("target_count")]
        public int? TargetCount
        {
            get; set;
        }

        /// <summary>Gets or sets the names of columns used as input features.</summary>
        [JsonPropertyName("feature_columns")]
        public List<string>? FeatureColumns
        {
            get; set;
        }

        /// <summary>Gets or sets the names of target columns.</summary>
        [JsonPropertyName("target_columns")]
        public List<string>? TargetColumns
        {
            get; set;
        }

        /// <summary>Gets or sets the number of missing cells reported for the dataset.</summary>
        [JsonPropertyName("missing_cell_count")]
        public int? MissingCellCount
        {
            get; set;
        }

        /// <summary>Gets or sets the format of the input or reported dataset file.</summary>
        [JsonPropertyName("file_format")]
        public string? FileFormat
        {
            get; set;
        }

        /// <summary>Gets or sets the task type associated with the dataset.</summary>
        [JsonPropertyName("task_type")]
        public string? TaskType
        {
            get; set;
        }

        /// <summary>Gets or sets the kind of source used to obtain the dataset.</summary>
        [JsonPropertyName("source_kind")]
        public string? SourceKind
        {
            get; set;
        }
    }

    /// <summary>Contains descriptive and structural dataset metadata.</summary>
    public sealed class MetadataModel
    {
        /// <summary>Gets or sets the name of the dataset.</summary>
        [JsonPropertyName("dataset_name")]
        public string? DatasetName
        {
            get; set;
        }

        /// <summary>Gets or sets the scikit-learn version reported in the metadata.</summary>
        [JsonPropertyName("sklearn_version")]
        public string? SklearnVersion
        {
            get; set;
        }

        /// <summary>Gets or sets the excerpt of the dataset description.</summary>
        [JsonPropertyName("description_excerpt")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? DescriptionExcerpt
        {
            get; set;
        }

        /// <summary>Gets or sets the names of targets or classes reported in dataset metadata.</summary>
        [JsonPropertyName("target_names")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? TargetNames
        {
            get; set;
        }

        /// <summary>Gets or sets the storage representation reported for the dataset.</summary>
        [JsonPropertyName("storage")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Storage
        {
            get; set;
        }

        /// <summary>Gets or sets the number of nonzero entries in the reported data matrix.</summary>
        [JsonPropertyName("nonzero_count")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? NonzeroCount
        {
            get; set;
        }

        /// <summary>Gets or sets the dimensions of the reported data matrix.</summary>
        [JsonPropertyName("matrix_shape")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<int>? MatrixShape
        {
            get; set;
        }
    }

    /// <summary>Contains runtime details captured during the execution.</summary>
    public sealed class RuntimeModel
    {
        /// <summary>Gets or sets the uTC timestamp when the runtime information was captured.</summary>
        [JsonPropertyName("captured_at_utc")]
        public DateTimeOffset? CapturedAtUtc
        {
            get; set;
        }

        /// <summary>Gets or sets the python runtime information.</summary>
        [JsonPropertyName("python")]
        public PythonModel? Python
        {
            get; set;
        }

        /// <summary>Gets or sets the package names and versions reported by the runtime.</summary>
        [JsonPropertyName("packages")]
        public Dictionary<string, string>? Packages
        {
            get; set;
        }

        /// <summary>Gets or sets the environment information reported by the runtime.</summary>
        [JsonPropertyName("environment")]
        public EnvironmentModel? Environment
        {
            get; set;
        }
    }

    /// <summary>Contains Python version and implementation information.</summary>
    public sealed class PythonModel
    {
        /// <summary>Gets or sets the version reported by the runtime.</summary>
        [JsonPropertyName("version")]
        public string? Version
        {
            get; set;
        }

        /// <summary>Gets or sets the python implementation reported by the runtime.</summary>
        [JsonPropertyName("implementation")]
        public string? Implementation
        {
            get; set;
        }
    }

    /// <summary>Contains operating system, architecture and region information.</summary>
    public sealed class EnvironmentModel
    {
        /// <summary>Gets or sets the operating system reported by the runtime.</summary>
        [JsonPropertyName("os")]
        public string? Os
        {
            get; set;
        }

        /// <summary>Gets or sets the operating system release reported by the runtime.</summary>
        [JsonPropertyName("os_release")]
        public string? OsRelease
        {
            get; set;
        }

        /// <summary>Gets or sets the processor architecture of the runtime environment.</summary>
        [JsonPropertyName("architecture")]
        public string? Architecture
        {
            get; set;
        }

        /// <summary>Gets or sets the region reported by the runtime environment.</summary>
        [JsonPropertyName("region")]
        public string? Region
        {
            get; set;
        }
    }
}
