using ParallelModel.Sdk.Exceptions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.ML.ModelSelection.Models;

/// <summary>Contains the reported result of a ParallelModel model selection job.</summary>
public sealed class ParallelModelModelSelectionResultResponseModel
{
    /// <summary>Gets or sets the identifier of the job.</summary>
    [JsonPropertyName("jobId")]
    public Guid JobId
    {
        get; set;
    }

    /// <summary>Gets or sets the execution metadata reported in the result.</summary>
    [JsonPropertyName("execution")]
    public ParallelModelModelSelectionResultExecutionModel Execution { get; set; } = new();

    /// <summary>Gets or sets the identifier of the model selection algorithm.</summary>
    [JsonPropertyName("algorithm_type")]
    public string AlgorithmType { get; set; } = string.Empty;

    /// <summary>Gets or sets the statistics reported for the model selection job.</summary>
    [JsonPropertyName("stats")]
    public ParallelModelModelSelectionResultStatsModel Stats { get; set; } = new();

    /// <summary>Gets or sets the effective algorithm parameters reported in the result.</summary>
    [JsonPropertyName("effective_params")]
    public ParallelModelModelSelectionResultEffectiveParamsModel EffectiveParams { get; set; } = new();

    /// <summary>Gets or sets the learned estimator information reported in the result.</summary>
    [JsonPropertyName("learned")]
    public ParallelModelModelSelectionResultLearnedModel Learned { get; set; } = new();

    /// <summary>Gets or sets the warnings reported in the job result.</summary>
    [JsonPropertyName("warnings")]
    public List<JsonElement> Warnings { get; set; } = new();

    /// <summary>Gets or sets the runtime information reported in the result.</summary>
    [JsonPropertyName("runtime")]
    public ParallelModelModelSelectionResultRuntimeModel Runtime { get; set; } = new();

    /// <summary>Gets or sets the format of the generated artifacts.</summary>
    [JsonPropertyName("artifact_format")]
    public string ArtifactFormat { get; set; } = string.Empty;

    /// <summary>Gets or sets the name or path of the generated artifact archive.</summary>
    [JsonPropertyName("artifact_archive")]
    public string ArtifactArchive { get; set; } = string.Empty;

    /// <summary>Gets or sets the files reported in the artifact manifest.</summary>
    [JsonPropertyName("artifact_files")]
    public List<string> ArtifactFiles { get; set; } = new();

    /// <summary>Parses the JSON payload into the declared response model.</summary>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The parsed payload represented by the declared return type.</returns>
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

    /// <summary>Parses the JSON payload into the declared response model.</summary>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The parsed payload represented by the declared return type.</returns>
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

    /// <summary>Deserializes the JSON element into the requested type.</summary>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The deserialized value.</returns>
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

/// <summary>Contains execution information reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultExecutionModel
{
    /// <summary>Gets or sets the name of the job execution.</summary>
    [JsonPropertyName("executionName")]
    public string ExecutionName { get; set; } = string.Empty;

    /// <summary>Gets or sets the name of the job.</summary>
    [JsonPropertyName("jobName")]
    public string JobName { get; set; } = string.Empty;

    /// <summary>Gets or sets the container information reported for the execution.</summary>
    [JsonPropertyName("container")]
    public ParallelModelModelSelectionResultContainerModel Container { get; set; } = new();
}

/// <summary>Contains container information reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultContainerModel
{
    /// <summary>Gets or sets the hostname reported by the execution container.</summary>
    [JsonPropertyName("hostname")]
    public string Hostname { get; set; } = string.Empty;

    /// <summary>Gets or sets the replica name reported by the execution container.</summary>
    [JsonPropertyName("replicaName")]
    public string ReplicaName { get; set; } = string.Empty;

    /// <summary>Gets or sets the process identifier reported by the execution container.</summary>
    [JsonPropertyName("processId")]
    public int ProcessId
    {
        get; set;
    }
}

/// <summary>Contains stats information reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultStatsModel
{
    /// <summary>Gets or sets the number of dataset rows.</summary>
    [JsonPropertyName("row_count")]
    public int RowCount
    {
        get; set;
    }

    /// <summary>Gets or sets the number of dataset columns.</summary>
    [JsonPropertyName("column_count")]
    public int ColumnCount
    {
        get; set;
    }

    /// <summary>Gets or sets the number of feature columns.</summary>
    [JsonPropertyName("feature_count")]
    public int FeatureCount
    {
        get; set;
    }

    /// <summary>Gets or sets the number of rows in the training partition.</summary>
    [JsonPropertyName("training_row_count")]
    public int TrainingRowCount
    {
        get; set;
    }

    /// <summary>Gets or sets the number of rows in the test partition.</summary>
    [JsonPropertyName("test_row_count")]
    public int TestRowCount
    {
        get; set;
    }

    /// <summary>Gets or sets the names of columns used as input features.</summary>
    [JsonPropertyName("feature_columns")]
    public List<string> FeatureColumns { get; set; } = new();

    /// <summary>Gets or sets the names of target columns.</summary>
    [JsonPropertyName("target_columns")]
    public List<string> TargetColumns { get; set; } = new();

    /// <summary>Gets or sets the format of the input or reported dataset file.</summary>
    [JsonPropertyName("file_format")]
    public string FileFormat { get; set; } = string.Empty;

    /// <summary>Gets or sets the task type associated with the dataset.</summary>
    [JsonPropertyName("task_type")]
    public string TaskType { get; set; } = string.Empty;

    /// <summary>Gets or sets the evaluation metrics reported by the job.</summary>
    [JsonPropertyName("metrics")]
    public ParallelModelModelSelectionResultMetricsModel Metrics { get; set; } = new();
}

/// <summary>Contains metrics information reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultMetricsModel
{
    /// <summary>Gets or sets the number of artifacts reported for the job.</summary>
    [JsonPropertyName("artifact_count")]
    public int ArtifactCount
    {
        get; set;
    }
}

/// <summary>Contains effective algorithm parameters reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultEffectiveParamsModel
{
    /// <summary>Gets or sets the configuration of the base estimator.</summary>
    [JsonPropertyName("estimator")]
    public ParallelModelModelSelectionResultEstimatorModel? Estimator
    {
        get; set;
    }

    /// <summary>Gets or sets the cross-validation configuration expressed as an integer.</summary>
    [JsonPropertyName("cv")]
    public int? Cv
    {
        get; set;
    }

    /// <summary>Gets or sets the number of parallel jobs requested for execution.</summary>
    [JsonPropertyName("n_jobs")]
    public int? NJobs
    {
        get; set;
    }

    /// <summary>Gets or sets the name of the parameter varied in a validation curve.</summary>
    [JsonPropertyName("param_name")]
    public string? ParamName
    {
        get; set;
    }

    /// <summary>Gets or sets the values of the parameter evaluated in a validation curve.</summary>
    [JsonPropertyName("param_range")]
    public List<double>? ParamRange
    {
        get; set;
    }

    /// <summary>Gets or sets whether the estimator is treated as a classifier.</summary>
    [JsonPropertyName("classifier")]
    public bool? Classifier
    {
        get; set;
    }

    /// <summary>Gets or sets the estimator method used to generate predictions.</summary>
    [JsonPropertyName("method")]
    public string? Method
    {
        get; set;
    }

    /// <summary>Gets or sets the decision threshold configured for the classifier.</summary>
    [JsonPropertyName("threshold")]
    public double? Threshold
    {
        get; set;
    }

    /// <summary>Gets or sets the estimator response method used for scoring or thresholding.</summary>
    [JsonPropertyName("response_method")]
    public string? ResponseMethod
    {
        get; set;
    }

    /// <summary>Gets or sets the grid of candidate hyperparameter values.</summary>
    [JsonPropertyName("param_grid")]
    public Dictionary<string, JsonElement>? ParamGrid
    {
        get; set;
    }

    /// <summary>Gets or sets the distributions or candidate values for randomized parameter search.</summary>
    [JsonPropertyName("param_distributions")]
    public Dictionary<string, JsonElement>? ParamDistributions
    {
        get; set;
    }

    /// <summary>Gets or sets the number of parameter settings sampled during randomized search.</summary>
    [JsonPropertyName("n_iter")]
    public int? NIter
    {
        get; set;
    }

    /// <summary>Gets or sets the random state used to control randomized operations.</summary>
    [JsonPropertyName("random_state")]
    public int? RandomState
    {
        get; set;
    }

    /// <summary>Gets or sets the number of splits or folds to generate.</summary>
    [JsonPropertyName("n_splits")]
    public int? NSplits
    {
        get; set;
    }

    /// <summary>Gets or sets whether data is shuffled.</summary>
    [JsonPropertyName("shuffle")]
    public bool? Shuffle
    {
        get; set;
    }

    /// <summary>Gets or sets the training set sizes evaluated by the learning curve.</summary>
    [JsonPropertyName("train_sizes")]
    public List<double>? TrainSizes
    {
        get; set;
    }

    /// <summary>Gets or sets the number of samples held out in each leave-p-out split.</summary>
    [JsonPropertyName("p")]
    public int? P
    {
        get; set;
    }

    /// <summary>Gets or sets the number of permutations used to evaluate the score.</summary>
    [JsonPropertyName("n_permutations")]
    public int? NPermutations
    {
        get; set;
    }

    /// <summary>Gets or sets the number of times cross-validation is repeated.</summary>
    [JsonPropertyName("n_repeats")]
    public int? NRepeats
    {
        get; set;
    }

    /// <summary>Gets or sets the size or proportion of the test partition as specified by the value.</summary>
    [JsonPropertyName("test_size")]
    public double? TestSize
    {
        get; set;
    }

    /// <summary>Gets or sets whether stratified splitting is requested.</summary>
    [JsonPropertyName("stratify")]
    public bool? Stratify
    {
        get; set;
    }

    /// <summary>Gets or sets the threshold values reported by the job.</summary>
    [JsonPropertyName("thresholds")]
    public int? Thresholds
    {
        get; set;
    }

    /// <summary>Gets or sets whether cross-validation results are retained.</summary>
    [JsonPropertyName("store_cv_results")]
    public bool? StoreCvResults
    {
        get; set;
    }
}

/// <summary>Contains estimator information reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultEstimatorModel
{
    /// <summary>Gets or sets the identifier of the configured estimator type.</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    /// <summary>Gets or sets the parameters for the configured estimator.</summary>
    [JsonPropertyName("params")]
    public Dictionary<string, JsonElement> Params { get; set; } = new();
}

/// <summary>Contains learned information reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultLearnedModel
{
    /// <summary>Gets or sets the configuration of the base estimator.</summary>
    [JsonPropertyName("estimator")]
    public string? Estimator
    {
        get; set;
    }

    /// <summary>Gets or sets the mean validation scores for the evaluated parameter settings.</summary>
    [JsonPropertyName("mean_validation_scores")]
    public List<double>? MeanValidationScores
    {
        get; set;
    }

    /// <summary>Gets or sets the number of cross-validation folds reported.</summary>
    [JsonPropertyName("fold_count")]
    public int? FoldCount
    {
        get; set;
    }

    /// <summary>Gets or sets the sizes of the reported cross-validation folds.</summary>
    [JsonPropertyName("fold_sizes")]
    public List<ParallelModelModelSelectionResultFoldSizeModel>? FoldSizes
    {
        get; set;
    }

    /// <summary>Gets or sets the reported time spent fitting the estimator.</summary>
    [JsonPropertyName("fit_time")]
    public double? FitTime
    {
        get; set;
    }

    /// <summary>Gets or sets the reported time spent scoring the estimator.</summary>
    [JsonPropertyName("score_time")]
    public double? ScoreTime
    {
        get; set;
    }

    /// <summary>Gets or sets the score reported for the test partition.</summary>
    [JsonPropertyName("test_score")]
    public double? TestScore
    {
        get; set;
    }

    /// <summary>Gets or sets the number of predictions reported by the job.</summary>
    [JsonPropertyName("prediction_count")]
    public int? PredictionCount
    {
        get; set;
    }

    /// <summary>Gets or sets the scores reported by the evaluation.</summary>
    [JsonPropertyName("scores")]
    public List<double>? Scores
    {
        get; set;
    }

    /// <summary>Gets or sets the mean score reported across evaluations.</summary>
    [JsonPropertyName("mean_score")]
    public double? MeanScore
    {
        get; set;
    }

    /// <summary>Gets or sets the standard deviation of the reported scores.</summary>
    [JsonPropertyName("std_score")]
    public double? StdScore
    {
        get; set;
    }

    /// <summary>Gets or sets the decision threshold configured for the classifier.</summary>
    [JsonPropertyName("threshold")]
    public double? Threshold
    {
        get; set;
    }

    /// <summary>Gets or sets the score reported for the best candidate.</summary>
    [JsonPropertyName("best_score")]
    public double? BestScore
    {
        get; set;
    }

    /// <summary>Gets or sets the index of the best candidate in the search results.</summary>
    [JsonPropertyName("best_index")]
    public int? BestIndex
    {
        get; set;
    }

    /// <summary>Gets or sets the parameter values of the best candidate.</summary>
    [JsonPropertyName("best_params")]
    public Dictionary<string, JsonElement>? BestParams
    {
        get; set;
    }

    /// <summary>Gets or sets the best estimator reported by the search.</summary>
    [JsonPropertyName("best_estimator")]
    public string? BestEstimator
    {
        get; set;
    }

    /// <summary>Gets or sets the training set sizes evaluated by the learning curve.</summary>
    [JsonPropertyName("train_sizes")]
    public List<int>? TrainSizes
    {
        get; set;
    }

    /// <summary>Gets or sets the number of candidate configurations evaluated.</summary>
    [JsonPropertyName("candidate_count")]
    public int? CandidateCount
    {
        get; set;
    }

    /// <summary>Gets or sets the score reported for the evaluation.</summary>
    [JsonPropertyName("score")]
    public double? Score
    {
        get; set;
    }

    /// <summary>Gets or sets the reported permutation-test p-value.</summary>
    [JsonPropertyName("p_value")]
    public double? PValue
    {
        get; set;
    }
}

/// <summary>Contains fold size information reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultFoldSizeModel
{
    /// <summary>Gets or sets the number of samples in the train portion of the fold.</summary>
    [JsonPropertyName("train")]
    public int Train
    {
        get; set;
    }

    /// <summary>Gets or sets the number of samples in the test portion of the fold.</summary>
    [JsonPropertyName("test")]
    public int Test
    {
        get; set;
    }
}

/// <summary>Contains runtime information reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultRuntimeModel
{
    /// <summary>Gets or sets the UTC timestamp when the runtime information was captured.</summary>
    [JsonPropertyName("captured_at_utc")]
    public DateTimeOffset CapturedAtUtc
    {
        get; set;
    }

    /// <summary>Gets or sets the Python runtime information.</summary>
    [JsonPropertyName("python")]
    public ParallelModelModelSelectionResultPythonModel Python { get; set; } = new();

    /// <summary>Gets or sets the package names and versions reported by the runtime.</summary>
    [JsonPropertyName("packages")]
    public Dictionary<string, string> Packages { get; set; } = new();

    /// <summary>Gets or sets the environment information reported by the runtime.</summary>
    [JsonPropertyName("environment")]
    public ParallelModelModelSelectionResultEnvironmentModel Environment { get; set; } = new();
}

/// <summary>Contains python information reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultPythonModel
{
    /// <summary>Gets or sets the version reported by the runtime.</summary>
    [JsonPropertyName("version")]
    public string Version { get; set; } = string.Empty;

    /// <summary>Gets or sets the Python implementation reported by the runtime.</summary>
    [JsonPropertyName("implementation")]
    public string Implementation { get; set; } = string.Empty;
}

/// <summary>Contains environment information reported by the model selection job.</summary>
public sealed class ParallelModelModelSelectionResultEnvironmentModel
{
    /// <summary>Gets or sets the operating system reported by the runtime.</summary>
    [JsonPropertyName("os")]
    public string Os { get; set; } = string.Empty;

    /// <summary>Gets or sets the operating system release reported by the runtime.</summary>
    [JsonPropertyName("os_release")]
    public string OsRelease { get; set; } = string.Empty;

    /// <summary>Gets or sets the processor architecture of the runtime environment.</summary>
    [JsonPropertyName("architecture")]
    public string Architecture { get; set; } = string.Empty;

    /// <summary>Gets or sets the region reported by the runtime environment.</summary>
    [JsonPropertyName("region")]
    public string Region { get; set; } = string.Empty;
}
