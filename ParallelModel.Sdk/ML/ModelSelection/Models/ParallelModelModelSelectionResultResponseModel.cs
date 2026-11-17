using ParallelModel.Sdk.Exceptions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.ModelSelection.Models;

public sealed class ParallelModelModelSelectionResultResponseModel
{
    [JsonPropertyName("jobId")]
    public Guid JobId
    {
        get; set;
    }

    [JsonPropertyName("execution")]
    public ParallelModelModelSelectionResultExecutionModel Execution { get; set; } = new();

    [JsonPropertyName("algorithm_type")]
    public string AlgorithmType { get; set; } = string.Empty;

    [JsonPropertyName("stats")]
    public ParallelModelModelSelectionResultStatsModel Stats { get; set; } = new();

    [JsonPropertyName("effective_params")]
    public ParallelModelModelSelectionResultEffectiveParamsModel EffectiveParams { get; set; } = new();

    [JsonPropertyName("learned")]
    public ParallelModelModelSelectionResultLearnedModel Learned { get; set; } = new();

    [JsonPropertyName("warnings")]
    public List<JsonElement> Warnings { get; set; } = new();

    [JsonPropertyName("runtime")]
    public ParallelModelModelSelectionResultRuntimeModel Runtime { get; set; } = new();

    [JsonPropertyName("artifact_format")]
    public string ArtifactFormat { get; set; } = string.Empty;

    [JsonPropertyName("artifact_archive")]
    public string ArtifactArchive { get; set; } = string.Empty;

    [JsonPropertyName("artifact_files")]
    public List<string> ArtifactFiles { get; set; } = new();

    public static ParallelModelModelSelectionResultResponseModel FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("Response JSON must be non-empty.", nameof(json));

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return Deserialize(document.RootElement);
        }
        catch (JsonException ex)
        {
            throw new ParallelModelResponseDecodeException(
                "Unable to decode model-selection result response.", ex);
        }
    }

    public static ParallelModelModelSelectionResultResponseModel FromJson(JsonElement json)
    {
        try
        {
            return Deserialize(json);
        }
        catch (JsonException ex)
        {
            throw new ParallelModelResponseDecodeException(
                "Unable to decode model-selection result response.", ex);
        }
    }

    private static ParallelModelModelSelectionResultResponseModel Deserialize(JsonElement json)
    {
        if (json.ValueKind != JsonValueKind.Object)
            throw new JsonException("Model-selection result response must be a JSON object.");
        if (!json.TryGetProperty("jobId", out _) ||
            !json.TryGetProperty("algorithm_type", out _) ||
            !json.TryGetProperty("artifact_files", out _))
            throw new JsonException(
                "Model-selection result response is missing jobId, algorithm_type, or artifact_files.");

        return json.Deserialize<ParallelModelModelSelectionResultResponseModel>()
            ?? throw new JsonException("Model-selection result response was null.");
    }
}

public sealed class ParallelModelModelSelectionResultExecutionModel
{
    [JsonPropertyName("executionName")]
    public string ExecutionName { get; set; } = string.Empty;

    [JsonPropertyName("jobName")]
    public string JobName { get; set; } = string.Empty;

    [JsonPropertyName("container")]
    public ParallelModelModelSelectionResultContainerModel Container { get; set; } = new();
}

public sealed class ParallelModelModelSelectionResultContainerModel
{
    [JsonPropertyName("hostname")]
    public string Hostname { get; set; } = string.Empty;

    [JsonPropertyName("replicaName")]
    public string ReplicaName { get; set; } = string.Empty;

    [JsonPropertyName("processId")]
    public int ProcessId
    {
        get; set;
    }
}

public sealed class ParallelModelModelSelectionResultStatsModel
{
    [JsonPropertyName("row_count")]
    public int RowCount
    {
        get; set;
    }

    [JsonPropertyName("column_count")]
    public int ColumnCount
    {
        get; set;
    }

    [JsonPropertyName("feature_count")]
    public int FeatureCount
    {
        get; set;
    }

    [JsonPropertyName("training_row_count")]
    public int TrainingRowCount
    {
        get; set;
    }

    [JsonPropertyName("test_row_count")]
    public int TestRowCount
    {
        get; set;
    }

    [JsonPropertyName("feature_columns")]
    public List<string> FeatureColumns { get; set; } = new();

    [JsonPropertyName("target_columns")]
    public List<string> TargetColumns { get; set; } = new();

    [JsonPropertyName("file_format")]
    public string FileFormat { get; set; } = string.Empty;

    [JsonPropertyName("task_type")]
    public string TaskType { get; set; } = string.Empty;

    [JsonPropertyName("metrics")]
    public ParallelModelModelSelectionResultMetricsModel Metrics { get; set; } = new();
}

public sealed class ParallelModelModelSelectionResultMetricsModel
{
    [JsonPropertyName("artifact_count")]
    public int ArtifactCount
    {
        get; set;
    }
}

public sealed class ParallelModelModelSelectionResultEffectiveParamsModel
{
    [JsonPropertyName("estimator")]
    public ParallelModelModelSelectionResultEstimatorModel? Estimator
    {
        get; set;
    }

    [JsonPropertyName("cv")]
    public int? Cv
    {
        get; set;
    }

    [JsonPropertyName("n_jobs")]
    public int? NJobs
    {
        get; set;
    }

    [JsonPropertyName("param_name")]
    public string? ParamName
    {
        get; set;
    }

    [JsonPropertyName("param_range")]
    public List<double>? ParamRange
    {
        get; set;
    }

    [JsonPropertyName("classifier")]
    public bool? Classifier
    {
        get; set;
    }

    [JsonPropertyName("method")]
    public string? Method
    {
        get; set;
    }

    [JsonPropertyName("threshold")]
    public double? Threshold
    {
        get; set;
    }

    [JsonPropertyName("response_method")]
    public string? ResponseMethod
    {
        get; set;
    }

    [JsonPropertyName("param_grid")]
    public Dictionary<string, JsonElement>? ParamGrid
    {
        get; set;
    }

    [JsonPropertyName("param_distributions")]
    public Dictionary<string, JsonElement>? ParamDistributions
    {
        get; set;
    }

    [JsonPropertyName("n_iter")]
    public int? NIter
    {
        get; set;
    }

    [JsonPropertyName("random_state")]
    public int? RandomState
    {
        get; set;
    }

    [JsonPropertyName("n_splits")]
    public int? NSplits
    {
        get; set;
    }

    [JsonPropertyName("shuffle")]
    public bool? Shuffle
    {
        get; set;
    }

    [JsonPropertyName("train_sizes")]
    public List<double>? TrainSizes
    {
        get; set;
    }

    [JsonPropertyName("p")]
    public int? P
    {
        get; set;
    }

    [JsonPropertyName("n_permutations")]
    public int? NPermutations
    {
        get; set;
    }

    [JsonPropertyName("n_repeats")]
    public int? NRepeats
    {
        get; set;
    }

    [JsonPropertyName("test_size")]
    public double? TestSize
    {
        get; set;
    }

    [JsonPropertyName("stratify")]
    public bool? Stratify
    {
        get; set;
    }

    [JsonPropertyName("thresholds")]
    public int? Thresholds
    {
        get; set;
    }

    [JsonPropertyName("store_cv_results")]
    public bool? StoreCvResults
    {
        get; set;
    }
}

public sealed class ParallelModelModelSelectionResultEstimatorModel
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("params")]
    public Dictionary<string, JsonElement> Params { get; set; } = new();
}

public sealed class ParallelModelModelSelectionResultLearnedModel
{
    [JsonPropertyName("estimator")]
    public string? Estimator
    {
        get; set;
    }

    [JsonPropertyName("mean_validation_scores")]
    public List<double>? MeanValidationScores
    {
        get; set;
    }

    [JsonPropertyName("fold_count")]
    public int? FoldCount
    {
        get; set;
    }

    [JsonPropertyName("fold_sizes")]
    public List<ParallelModelModelSelectionResultFoldSizeModel>? FoldSizes
    {
        get; set;
    }

    [JsonPropertyName("fit_time")]
    public double? FitTime
    {
        get; set;
    }

    [JsonPropertyName("score_time")]
    public double? ScoreTime
    {
        get; set;
    }

    [JsonPropertyName("test_score")]
    public double? TestScore
    {
        get; set;
    }

    [JsonPropertyName("prediction_count")]
    public int? PredictionCount
    {
        get; set;
    }

    [JsonPropertyName("scores")]
    public List<double>? Scores
    {
        get; set;
    }

    [JsonPropertyName("mean_score")]
    public double? MeanScore
    {
        get; set;
    }

    [JsonPropertyName("std_score")]
    public double? StdScore
    {
        get; set;
    }

    [JsonPropertyName("threshold")]
    public double? Threshold
    {
        get; set;
    }

    [JsonPropertyName("best_score")]
    public double? BestScore
    {
        get; set;
    }

    [JsonPropertyName("best_index")]
    public int? BestIndex
    {
        get; set;
    }

    [JsonPropertyName("best_params")]
    public Dictionary<string, JsonElement>? BestParams
    {
        get; set;
    }

    [JsonPropertyName("best_estimator")]
    public string? BestEstimator
    {
        get; set;
    }

    [JsonPropertyName("train_sizes")]
    public List<int>? TrainSizes
    {
        get; set;
    }

    [JsonPropertyName("candidate_count")]
    public int? CandidateCount
    {
        get; set;
    }

    [JsonPropertyName("score")]
    public double? Score
    {
        get; set;
    }

    [JsonPropertyName("p_value")]
    public double? PValue
    {
        get; set;
    }
}

public sealed class ParallelModelModelSelectionResultFoldSizeModel
{
    [JsonPropertyName("train")]
    public int Train
    {
        get; set;
    }

    [JsonPropertyName("test")]
    public int Test
    {
        get; set;
    }
}

public sealed class ParallelModelModelSelectionResultRuntimeModel
{
    [JsonPropertyName("captured_at_utc")]
    public DateTimeOffset CapturedAtUtc
    {
        get; set;
    }

    [JsonPropertyName("python")]
    public ParallelModelModelSelectionResultPythonModel Python { get; set; } = new();

    [JsonPropertyName("packages")]
    public Dictionary<string, string> Packages { get; set; } = new();

    [JsonPropertyName("environment")]
    public ParallelModelModelSelectionResultEnvironmentModel Environment { get; set; } = new();
}

public sealed class ParallelModelModelSelectionResultPythonModel
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    [JsonPropertyName("implementation")]
    public string Implementation { get; set; } = string.Empty;
}

public sealed class ParallelModelModelSelectionResultEnvironmentModel
{
    [JsonPropertyName("os")]
    public string Os { get; set; } = string.Empty;

    [JsonPropertyName("os_release")]
    public string OsRelease { get; set; } = string.Empty;

    [JsonPropertyName("architecture")]
    public string Architecture { get; set; } = string.Empty;

    [JsonPropertyName("region")]
    public string Region { get; set; } = string.Empty;
}
