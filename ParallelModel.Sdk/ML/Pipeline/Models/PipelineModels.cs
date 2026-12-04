namespace ParallelModel.Sdk.ML.Pipeline.Models
{
    public enum PipelineMode
    {
        Training, PreparationOnly, DiagnosticTraining
    }

    public enum PipelinePartition
    {
        Dataset, Train, Test, Both
    }

    public enum PipelineDataKind
    {
        Text, Numeric, Categorical, Mixed
    }

    public enum PipelineStepKind
    {
        Selection, Transformation, Training, Dataset, Prediction
    }

    public enum PipelineOperation
    {
        Send, Status, Logs, Result, Extract, Upload, Download, Inspect, Predict
    }

    public enum PipelineExecutionStatus
    {
        Succeeded, Failed, Cancelled
    }

    public sealed record PipelineDatasetReference(Guid BlobId, string FileFormat, PipelineDataKind DataKind,
        IReadOnlyList<string> FeatureColumns, string? TargetColumn, string EncryptionKeyReference);

    public sealed record PipelineInput(Guid ModelId, PipelineDatasetReference Dataset);

    public sealed record PipelineArtifactReference(Guid BlobId, string ArtifactPath, string FileFormat,
        PipelineDataKind DataKind, IReadOnlyList<string> FeatureColumns, string? TargetColumn,
        string EncryptionKeyReference, Guid SourceJobId, PipelinePartition Partition);

    public sealed record PipelinePartitionSet(PipelineArtifactReference Train, PipelineArtifactReference Test);

    public sealed record PipelineExtractedArtifact(Guid BlobId, string ArtifactPath, string Role,
        string EncryptionKeyReference, Guid SourceJobId, PipelinePartition Partition);

    public sealed record PipelineModelReference(Guid ModelBlobId, string ArtifactPath, string Module,
        string Algorithm, Guid TrainingJobId, IReadOnlyList<string> FeatureColumns, PipelineDataKind DataKind,
        string? TargetColumn, string EncryptionKeyReference,
        IReadOnlyList<PipelineExtractedArtifact> TransformationArtifacts, bool AcceptsRawInput);

    public sealed record PipelineOptions
    {
        public PipelineMode Mode { get; init; } = PipelineMode.Training;
        public PipelineDatasetInspectionOptions DatasetInspection { get; init; } = new();
        public required string ComputeSize
        {
            get; init;
        }
        public required Func<string, string> ResolveEncryptionKey
        {
            get; init;
        }
        public required string DefaultOutputKeyReference
        {
            get; init;
        }
        public IReadOnlyDictionary<string, string>? StepOutputKeyReferences
        {
            get; init;
        }
        public TimeSpan ApiTimeout { get; init; } = TimeSpan.FromSeconds(300);
        public TimeSpan PollingInterval { get; init; } = TimeSpan.FromSeconds(30);
        public TimeSpan StatusTimeout { get; init; } = TimeSpan.FromMinutes(10);
        public TimeSpan LogTimeout { get; init; } = TimeSpan.FromMinutes(5);
        public TimeSpan ResultTimeout { get; init; } = TimeSpan.FromMinutes(5);
        public TimeSpan ExtractTimeout { get; init; } = TimeSpan.FromMinutes(5);
        public TimeSpan? OverallTimeout
        {
            get; init;
        }
        public TimeSpan MinSendInterval { get; init; } = TimeSpan.FromSeconds(12);
        public int LogMaxAttempts { get; init; } = 10;
        public bool AllowIndependentPartitionFitForDiagnostics
        {
            get; init;
        }
        public bool ConfirmTrainingEvaluationContract
        {
            get; init;
        }
    }

    public sealed record PipelineResponseEvent(Guid RunId, int StepIndex, string StepName, string Module,
        string Algorithm, PipelinePartition Partition, Guid ModelId, Guid? JobId, PipelineOperation Operation,
        long Sequence, int Attempt, int? PollNumber, string? ArtifactPath, DateTimeOffset ReceivedAt, object Response);

    public delegate Task PipelineResponseHandler(PipelineResponseEvent response, CancellationToken cancellationToken);

    public sealed class PipelineCallbacks
    {
        public PipelineResponseHandler? OnResponse
        {
            get; init;
        }
        public PipelineResponseHandler? OnSend
        {
            get; init;
        }
        public PipelineResponseHandler? OnStatus
        {
            get; init;
        }
        public PipelineResponseHandler? OnLogs
        {
            get; init;
        }
        public PipelineResponseHandler? OnResult
        {
            get; init;
        }
        public PipelineResponseHandler? OnExtract
        {
            get; init;
        }
        public Func<PipelineStepResult, CancellationToken, Task>? OnStepCompleted
        {
            get; init;
        }
        public Func<PipelineFailure, CancellationToken, Task>? OnError
        {
            get; init;
        }
        public PipelineResponseHandler? OnUpload { get; init; }
        public PipelineResponseHandler? OnDownload { get; init; }
        public PipelineResponseHandler? OnInspect { get; init; }
        public PipelineResponseHandler? OnPredict { get; init; }
        internal PipelineResponseHandler? For(PipelineOperation operation) => operation switch
        {
            PipelineOperation.Send => OnSend,
            PipelineOperation.Status => OnStatus,
            PipelineOperation.Logs => OnLogs,
            PipelineOperation.Result => OnResult,
            PipelineOperation.Extract => OnExtract,
            PipelineOperation.Upload => OnUpload,
            PipelineOperation.Download => OnDownload,
            PipelineOperation.Inspect => OnInspect,
            PipelineOperation.Predict => OnPredict,
            _ => null
        };
    }
    public sealed record PipelineFailure(Guid RunId, int StepIndex, string Module, PipelinePartition Partition,
        PipelineOperation? Operation, Guid? JobId, int Attempt, bool WillRetry, Exception Exception);

    public sealed record PipelineJobResult(Guid? JobId, PipelinePartition Partition, IReadOnlyList<Guid> InputBlobIds,
        PipelineExecutionStatus Status, IReadOnlyList<PipelineResponseEvent> Responses,
        IReadOnlyList<PipelineExtractedArtifact> Artifacts, IReadOnlyList<PipelineFailure> Failures)
    {
        public object? SendResponse => Responses.FirstOrDefault(x => x.Operation == PipelineOperation.Send)?.Response;
        public IEnumerable<object> StatusResponses => Responses.Where(x => x.Operation == PipelineOperation.Status).Select(x => x.Response);
        public IEnumerable<object> LogResponses => Responses.Where(x => x.Operation == PipelineOperation.Logs).Select(x => x.Response);
        public object? ResultResponse => Responses.LastOrDefault(x => x.Operation == PipelineOperation.Result)?.Response;
        public IEnumerable<object> ExtractResponses => Responses.Where(x => x.Operation == PipelineOperation.Extract).Select(x => x.Response);
    }

    public sealed record PipelineStepResult(int Index, string Name, string Module, string Algorithm,
        PipelineExecutionStatus Status, IReadOnlyList<PipelineJobResult> Jobs, PipelinePartitionSet? Partitions,
        PipelineModelReference? Model, bool EvaluationReady)
    {
        public PipelineDatasetReference? Dataset { get; init; }
        public PipelineDatasetMetadata? DatasetMetadata { get; init; }
        public System.Text.Json.JsonElement? Prediction { get; init; }
    }

    public sealed record PipelineRunResult(Guid RunId, Guid ModelId, PipelineDatasetReference? Input,
        PipelineExecutionStatus Status, IReadOnlyList<PipelineStepResult> Steps, PipelinePartitionSet? FinalPartitions,
        PipelineModelReference? Model, bool EvaluationReady, PipelineFailure? Failure)
    {
        public PipelineDatasetReference? Dataset => Input;
        public PipelineDatasetMetadata? DatasetMetadata { get; init; }
        public System.Text.Json.JsonElement? Prediction { get; init; }
    }
}