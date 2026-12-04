namespace ParallelModel.Sdk.ML.Pipeline.Models
{
    /// <summary>Defines the available pipeline execution modes.</summary>
    /// <remarks>Training runs the training workflow; PreparationOnly stops at data preparation; DiagnosticTraining permits diagnostic training subject to the configured options.</remarks>
    public enum PipelineMode
    {
        /// <summary>
        /// Runs a training pipeline with a trainer and optional prediction, subject to the training validation rules.
        /// </summary>
        Training,
        /// <summary>
        /// Runs dataset acquisition, model selection and optional transformations without model training or prediction.
        /// </summary>
        PreparationOnly,
        /// <summary>
        /// Runs training in diagnostic mode, allowing independent partition fitting only when explicitly enabled.
        /// </summary>
        DiagnosticTraining
    }

    /// <summary>Identifies the dataset partition associated with an operation.</summary>
    /// <remarks>Dataset identifies the unsplit data; Train and Test identify their respective partitions; Both identifies operations associated with both partitions.</remarks>
    public enum PipelinePartition
    {
        /// <summary>
        /// Identifies the dataset before it is split into training and test partitions.
        /// </summary>
        Dataset,
        /// <summary>
        /// Identifies the training partition.
        /// </summary>
        Train,
        /// <summary>
        /// Identifies the test partition.
        /// </summary>
        Test,
        /// <summary>
        /// Identifies an operation or artifact associated with both training and test partitions.
        /// </summary>
        Both
    }

    /// <summary>Identifies the kind of data in a dataset or feature representation.</summary>
    /// <remarks>Text, Numeric and Categorical identify homogeneous data kinds; Mixed identifies data with multiple kinds.</remarks>
    public enum PipelineDataKind
    {
        /// <summary>
        /// Identifies text data.
        /// </summary>
        Text,
        /// <summary>
        /// Identifies numerical data.
        /// </summary>
        Numeric,
        /// <summary>
        /// Identifies categorical data.
        /// </summary>
        Categorical,
        /// <summary>
        /// Identifies data containing multiple data kinds.
        /// </summary>
        Mixed
    }

    /// <summary>Classifies the purpose of a pipeline step.</summary>
    /// <remarks>Selection splits data, Transformation changes its representation, Training fits a model, Dataset acquires data, and Prediction runs inference.</remarks>
    public enum PipelineStepKind
    {
        /// <summary>
        /// Identifies a model selection step that partitions the dataset.
        /// </summary>
        Selection,
        /// <summary>
        /// Identifies a step that transforms the data or its feature representation.
        /// </summary>
        Transformation,
        /// <summary>
        /// Identifies a step that fits a machine learning model.
        /// </summary>
        Training,
        /// <summary>
        /// Identifies a step that acquires or prepares the initial dataset reference.
        /// </summary>
        Dataset,
        /// <summary>
        /// Identifies a step that performs inference with a trained model.
        /// </summary>
        Prediction
    }

    /// <summary>Identifies operations reported through pipeline response events.</summary>
    /// <remarks>Values: Send, Status, Logs, Result, Extract, Upload, Download, Inspect, Predict.</remarks>
    public enum PipelineOperation
    {
        /// <summary>
        /// Identifies the submission of a job request.
        /// </summary>
        Send,
        /// <summary>
        /// Identifies retrieval of the job execution status.
        /// </summary>
        Status,
        /// <summary>
        /// Identifies retrieval of job logs.
        /// </summary>
        Logs,
        /// <summary>
        /// Identifies retrieval of the job result.
        /// </summary>
        Result,
        /// <summary>
        /// Identifies extraction of a file from a job artifact.
        /// </summary>
        Extract,
        /// <summary>
        /// Identifies uploading dataset content to blob storage.
        /// </summary>
        Upload,
        /// <summary>
        /// Identifies downloading blob content.
        /// </summary>
        Download,
        /// <summary>
        /// Identifies inspection of dataset content and metadata.
        /// </summary>
        Inspect,
        /// <summary>
        /// Identifies a prediction or inference request.
        /// </summary>
        Predict
    }

    /// <summary>Identifies the outcome of a pipeline execution.</summary>
    /// <remarks>Succeeded, Failed and Cancelled report the final outcome of execution.</remarks>
    public enum PipelineExecutionStatus
    {
        /// <summary>
        /// Indicates that pipeline execution completed successfully.
        /// </summary>
        Succeeded,
        /// <summary>
        /// Indicates that pipeline execution failed.
        /// </summary>
        Failed,
        /// <summary>
        /// Indicates that pipeline execution was cancelled.
        /// </summary>
        Cancelled
    }

    /// <summary>Identifies a dataset blob and its feature schema.</summary>
    /// <param name="BlobId">The identifier of the associated blob.</param>
    /// <param name="FileFormat">The format of the input or reported dataset file.</param>
    /// <param name="DataKind">The classification of the dataset or feature data.</param>
    /// <param name="FeatureColumns">The names of columns used as input features.</param>
    /// <param name="TargetColumn">The name of the target column used for supervised learning.</param>
    /// <param name="EncryptionKeyReference">The reference used to resolve the encryption key for the blob.</param>
    public sealed record PipelineDatasetReference(Guid BlobId, string FileFormat, PipelineDataKind DataKind,
        IReadOnlyList<string> FeatureColumns, string? TargetColumn, string EncryptionKeyReference);

    /// <summary>Identifies the model and initial dataset for a pipeline.</summary>
    /// <param name="ModelId">The identifier of the ParallelModel model.</param>
    /// <param name="Dataset">The dataset identifier or selection.</param>
    public sealed record PipelineInput(Guid ModelId, PipelineDatasetReference Dataset);

    /// <summary>Identifies an extracted artifact and its associated dataset schema.</summary>
    /// <param name="BlobId">The identifier of the associated blob.</param>
    /// <param name="ArtifactPath">The path of the file within the source artifact.</param>
    /// <param name="FileFormat">The format of the input or reported dataset file.</param>
    /// <param name="DataKind">The classification of the dataset or feature data.</param>
    /// <param name="FeatureColumns">The names of columns used as input features.</param>
    /// <param name="TargetColumn">The name of the target column used for supervised learning.</param>
    /// <param name="EncryptionKeyReference">The reference used to resolve the encryption key for the blob.</param>
    /// <param name="SourceJobId">The identifier of the job that produced the artifact.</param>
    /// <param name="Partition">The dataset partition associated with the operation.</param>
    public sealed record PipelineArtifactReference(Guid BlobId, string ArtifactPath, string FileFormat,
        PipelineDataKind DataKind, IReadOnlyList<string> FeatureColumns, string? TargetColumn,
        string EncryptionKeyReference, Guid SourceJobId, PipelinePartition Partition);

    /// <summary>Contains the training and test artifact references.</summary>
    /// <param name="Train">Whether the training partition is requested.</param>
    /// <param name="Test">The test partition or test-fold information.</param>
    public sealed record PipelinePartitionSet(PipelineArtifactReference Train, PipelineArtifactReference Test);

    /// <summary>Identifies an extracted artifact and its role in a job.</summary>
    /// <param name="BlobId">The identifier of the associated blob.</param>
    /// <param name="ArtifactPath">The path of the file within the source artifact.</param>
    /// <param name="Role">The logical role assigned to the artifact.</param>
    /// <param name="EncryptionKeyReference">The reference used to resolve the encryption key for the blob.</param>
    /// <param name="SourceJobId">The identifier of the job that produced the artifact.</param>
    /// <param name="Partition">The dataset partition associated with the operation.</param>
    public sealed record PipelineExtractedArtifact(Guid BlobId, string ArtifactPath, string Role,
        string EncryptionKeyReference, Guid SourceJobId, PipelinePartition Partition);

    /// <summary>Identifies a trained model artifact and the schema required for inference.</summary>
    /// <param name="ModelBlobId">The identifier of the blob containing the trained model.</param>
    /// <param name="ArtifactPath">The path of the file within the source artifact.</param>
    /// <param name="Module">The identifier of the pipeline module.</param>
    /// <param name="Algorithm">The algorithm selection for the estimator.</param>
    /// <param name="TrainingJobId">The identifier of the job that trained the model.</param>
    /// <param name="FeatureColumns">The names of columns used as input features.</param>
    /// <param name="DataKind">The classification of the dataset or feature data.</param>
    /// <param name="TargetColumn">The name of the target column used for supervised learning.</param>
    /// <param name="EncryptionKeyReference">The reference used to resolve the encryption key for the blob.</param>
    /// <param name="TransformationArtifacts">The artifacts retained from transformations preceding model training.</param>
    /// <param name="AcceptsRawInput">Whether the model reference accepts raw input.</param>
    public sealed record PipelineModelReference(Guid ModelBlobId, string ArtifactPath, string Module,
        string Algorithm, Guid TrainingJobId, IReadOnlyList<string> FeatureColumns, PipelineDataKind DataKind,
        string? TargetColumn, string EncryptionKeyReference,
        IReadOnlyList<PipelineExtractedArtifact> TransformationArtifacts, bool AcceptsRawInput);

    /// <summary>Configures execution mode, encryption, compute size and timeouts for a pipeline.</summary>
    public sealed record PipelineOptions
    {
        /// <summary>Gets or sets the execution mode selected for the pipeline.</summary>
        public PipelineMode Mode { get; init; } = PipelineMode.Training;
        /// <summary>Gets or sets the options used to inspect the dataset schema.</summary>
        public PipelineDatasetInspectionOptions DatasetInspection { get; init; } = new();
        /// <summary>Gets or sets the compute size identifier used for job submission.</summary>
        public required string ComputeSize
        {
            get; init;
        }
        /// <summary>Gets or sets the delegate that resolves a key reference to an encryption key.</summary>
        public required Func<string, string> ResolveEncryptionKey
        {
            get; init;
        }
        /// <summary>Gets or sets the default reference used to resolve output encryption keys.</summary>
        public required string DefaultOutputKeyReference
        {
            get; init;
        }
        /// <summary>Gets or sets the optional per-step overrides for output encryption key references.</summary>
        public IReadOnlyDictionary<string, string>? StepOutputKeyReferences
        {
            get; init;
        }
        /// <summary>Gets or sets the timeout applied to individual API requests.</summary>
        public TimeSpan ApiTimeout { get; init; } = TimeSpan.FromSeconds(300);
        /// <summary>Gets or sets the interval between job status checks.</summary>
        public TimeSpan PollingInterval { get; init; } = TimeSpan.FromSeconds(30);
        /// <summary>Gets or sets the time limit for waiting for job status completion.</summary>
        public TimeSpan StatusTimeout { get; init; } = TimeSpan.FromMinutes(10);
        /// <summary>Gets or sets the time limit for retrieving job logs.</summary>
        public TimeSpan LogTimeout { get; init; } = TimeSpan.FromMinutes(5);
        /// <summary>Gets or sets the time limit for retrieving job results.</summary>
        public TimeSpan ResultTimeout { get; init; } = TimeSpan.FromMinutes(5);
        /// <summary>Gets or sets the time limit for artifact extraction operations.</summary>
        public TimeSpan ExtractTimeout { get; init; } = TimeSpan.FromMinutes(5);
        /// <summary>Gets or sets the optional time limit for the entire pipeline run.</summary>
        public TimeSpan? OverallTimeout
        {
            get; init;
        }
        /// <summary>Gets or sets the minimum interval between job submissions.</summary>
        public TimeSpan MinSendInterval { get; init; } = TimeSpan.FromSeconds(12);
        /// <summary>Gets or sets the maximum number of attempts to retrieve job logs.</summary>
        public int LogMaxAttempts { get; init; } = 10;
        /// <summary>Gets or sets whether independent fitting of train and test transformations is allowed for diagnostic runs.</summary>
        public bool AllowIndependentPartitionFitForDiagnostics
        {
            get; init;
        }
        /// <summary>Gets or sets whether the caller confirms the training and evaluation contract.</summary>
        public bool ConfirmTrainingEvaluationContract
        {
            get; init;
        }
    }

    /// <summary>Represents an observed API response during pipeline execution.</summary>
    /// <param name="RunId">The identifier of the pipeline run.</param>
    /// <param name="StepIndex">The index of the step associated with the event or failure.</param>
    /// <param name="StepName">The name of the step associated with the response event.</param>
    /// <param name="Module">The identifier of the pipeline module.</param>
    /// <param name="Algorithm">The algorithm selection for the estimator.</param>
    /// <param name="Partition">The dataset partition associated with the operation.</param>
    /// <param name="ModelId">The identifier of the ParallelModel model.</param>
    /// <param name="JobId">The identifier of the job.</param>
    /// <param name="Operation">The operation associated with the response or failure.</param>
    /// <param name="Sequence">The sequence number assigned to the response event.</param>
    /// <param name="Attempt">The attempt number for the operation.</param>
    /// <param name="PollNumber">The polling sequence number, when applicable.</param>
    /// <param name="ArtifactPath">The path of the file within the source artifact.</param>
    /// <param name="ReceivedAt">The timestamp when the response was received.</param>
    /// <param name="Response">The response payload associated with the event.</param>
    public sealed record PipelineResponseEvent(Guid RunId, int StepIndex, string StepName, string Module,
        string Algorithm, PipelinePartition Partition, Guid ModelId, Guid? JobId, PipelineOperation Operation,
        long Sequence, int Attempt, int? PollNumber, string? ArtifactPath, DateTimeOffset ReceivedAt, object Response);

    /// <summary>Represents an asynchronous handler for a pipeline response event.</summary>
    /// <param name="response">The response or event to process.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task representing the asynchronous callback.</returns>
    public delegate Task PipelineResponseHandler(PipelineResponseEvent response, CancellationToken cancellationToken);

    /// <summary>Contains optional callbacks for pipeline responses, completion and errors.</summary>
    public sealed class PipelineCallbacks
    {
        /// <summary>Gets or sets the optional callback for pipeline response events.</summary>
        public PipelineResponseHandler? OnResponse
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback for send response events.</summary>
        public PipelineResponseHandler? OnSend
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback for status response events.</summary>
        public PipelineResponseHandler? OnStatus
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback for logs response events.</summary>
        public PipelineResponseHandler? OnLogs
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback for result response events.</summary>
        public PipelineResponseHandler? OnResult
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback for extract response events.</summary>
        public PipelineResponseHandler? OnExtract
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback for a completed pipeline step.</summary>
        public Func<PipelineStepResult, CancellationToken, Task>? OnStepCompleted
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback invoked when a pipeline failure is reported.</summary>
        public Func<PipelineFailure, CancellationToken, Task>? OnError
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback for upload response events.</summary>
        public PipelineResponseHandler? OnUpload
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback for download response events.</summary>
        public PipelineResponseHandler? OnDownload
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback for inspect response events.</summary>
        public PipelineResponseHandler? OnInspect
        {
            get; init;
        }
        /// <summary>Gets or sets the optional callback for predict response events.</summary>
        public PipelineResponseHandler? OnPredict
        {
            get; init;
        }
        /// <summary>Selects the callback associated with the specified pipeline operation.</summary>
        /// <param name="operation">The pipeline operation associated with the request or callback.</param>
        /// <returns>The matching callback, or null if none is configured.</returns>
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
    /// <summary>Describes an operation failure and its retry state.</summary>
    /// <param name="RunId">The identifier of the pipeline run.</param>
    /// <param name="StepIndex">The index of the step associated with the event or failure.</param>
    /// <param name="Module">The identifier of the pipeline module.</param>
    /// <param name="Partition">The dataset partition associated with the operation.</param>
    /// <param name="Operation">The operation associated with the response or failure.</param>
    /// <param name="JobId">The identifier of the job.</param>
    /// <param name="Attempt">The attempt number for the operation.</param>
    /// <param name="WillRetry">Whether another attempt is planned after the failure.</param>
    /// <param name="Exception">The exception associated with the failure.</param>
    public sealed record PipelineFailure(Guid RunId, int StepIndex, string Module, PipelinePartition Partition,
        PipelineOperation? Operation, Guid? JobId, int Attempt, bool WillRetry, Exception Exception);

    /// <summary>Contains the responses, artifacts and failures recorded for a pipeline job.</summary>
    /// <param name="JobId">The identifier of the job.</param>
    /// <param name="Partition">The dataset partition associated with the operation.</param>
    /// <param name="InputBlobIds">The identifiers of the input blobs used by the job.</param>
    /// <param name="Status">The job or operation status reported by the service.</param>
    /// <param name="Responses">The response events recorded during the job.</param>
    /// <param name="Artifacts">The artifacts extracted during the job.</param>
    /// <param name="Failures">The failures recorded during the job.</param>
    public sealed record PipelineJobResult(Guid? JobId, PipelinePartition Partition, IReadOnlyList<Guid> InputBlobIds,
        PipelineExecutionStatus Status, IReadOnlyList<PipelineResponseEvent> Responses,
        IReadOnlyList<PipelineExtractedArtifact> Artifacts, IReadOnlyList<PipelineFailure> Failures)
    {
        /// <summary>Gets the first submission response recorded for the job.</summary>
        public object? SendResponse => Responses.FirstOrDefault(x => x.Operation == PipelineOperation.Send)?.Response;
        /// <summary>Gets the responses collected from status operations.</summary>
        public IEnumerable<object> StatusResponses => Responses.Where(x => x.Operation == PipelineOperation.Status).Select(x => x.Response);
        /// <summary>Gets the responses collected from log operations.</summary>
        public IEnumerable<object> LogResponses => Responses.Where(x => x.Operation == PipelineOperation.Logs).Select(x => x.Response);
        /// <summary>Gets the last result response recorded for the job.</summary>
        public object? ResultResponse => Responses.LastOrDefault(x => x.Operation == PipelineOperation.Result)?.Response;
        /// <summary>Gets the responses collected from artifact extraction operations.</summary>
        public IEnumerable<object> ExtractResponses => Responses.Where(x => x.Operation == PipelineOperation.Extract).Select(x => x.Response);
    }

    /// <summary>Contains the execution outcome and outputs of a pipeline step.</summary>
    /// <param name="Index">The index of the pipeline step.</param>
    /// <param name="Name">The name associated with this configuration or output.</param>
    /// <param name="Module">The identifier of the pipeline module.</param>
    /// <param name="Algorithm">The algorithm selection for the estimator.</param>
    /// <param name="Status">The job or operation status reported by the service.</param>
    /// <param name="Jobs">The jobs recorded for the pipeline step.</param>
    /// <param name="Partitions">The current training and test artifact references.</param>
    /// <param name="Model">The reference to the trained model produced by the pipeline.</param>
    /// <param name="EvaluationReady">Whether the pipeline reports that the output is ready for evaluation.</param>
    public sealed record PipelineStepResult(int Index, string Name, string Module, string Algorithm,
        PipelineExecutionStatus Status, IReadOnlyList<PipelineJobResult> Jobs, PipelinePartitionSet? Partitions,
        PipelineModelReference? Model, bool EvaluationReady)
    {
        /// <summary>Gets or sets the dataset reference associated with the pipeline.</summary>
        public PipelineDatasetReference? Dataset
        {
            get; init;
        }
        /// <summary>Gets or sets the metadata collected by inspecting the dataset.</summary>
        public PipelineDatasetMetadata? DatasetMetadata
        {
            get; init;
        }
        /// <summary>Gets or sets the prediction response produced by the pipeline.</summary>
        public System.Text.Json.JsonElement? Prediction
        {
            get; init;
        }
    }

    /// <summary>Contains the final outcome and outputs of a pipeline run.</summary>
    /// <param name="RunId">The identifier of the pipeline run.</param>
    /// <param name="ModelId">The identifier of the ParallelModel model.</param>
    /// <param name="Input">The input configuration associated with the job.</param>
    /// <param name="Status">The job or operation status reported by the service.</param>
    /// <param name="Steps">The steps recorded or configured for the pipeline run.</param>
    /// <param name="FinalPartitions">The final training and test artifact references.</param>
    /// <param name="Model">The reference to the trained model produced by the pipeline.</param>
    /// <param name="EvaluationReady">Whether the pipeline reports that the output is ready for evaluation.</param>
    /// <param name="Failure">The failure recorded for the pipeline run.</param>
    public sealed record PipelineRunResult(Guid RunId, Guid ModelId, PipelineDatasetReference? Input,
        PipelineExecutionStatus Status, IReadOnlyList<PipelineStepResult> Steps, PipelinePartitionSet? FinalPartitions,
        PipelineModelReference? Model, bool EvaluationReady, PipelineFailure? Failure)
    {
        /// <summary>Gets or sets the dataset reference associated with the pipeline.</summary>
        public PipelineDatasetReference? Dataset => Input;
        /// <summary>Gets or sets the metadata collected by inspecting the dataset.</summary>
        public PipelineDatasetMetadata? DatasetMetadata
        {
            get; init;
        }
        /// <summary>Gets or sets the prediction response produced by the pipeline.</summary>
        public System.Text.Json.JsonElement? Prediction
        {
            get; init;
        }
    }
}