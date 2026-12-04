using ParallelModel.Sdk.ML.Pipeline.Internal;
using ParallelModel.Sdk.ML.Pipeline.Models;

namespace ParallelModel.Sdk.ML.Pipeline
{
    /// <summary>Configures and executes a sequence of machine learning pipeline steps.</summary>
    public sealed class ParallelModelPipeline
    {
        /// <summary>Underlying ParallelModel client used to send requests.</summary>
        private readonly ParallelModelClient _client;
        /// <summary>Pipeline client coordinating shared submission throttling.</summary>
        private readonly ParallelModelPipelineClient _owner;
        /// <summary>Identifier of the model associated with the pipeline.</summary>
        private readonly Guid _modelId;
        /// <summary>Initial dataset reference supplied when creating the pipeline.</summary>
        private readonly PipelineDatasetReference? _initialDataset;
        /// <summary>Options supplied when configuring the pipeline.</summary>
        private readonly PipelineOptions _options;
        /// <summary>Synchronization object protecting pipeline configuration and execution state.</summary>
        private readonly object _gate = new();
        /// <summary>Gets the configured pipeline step descriptors.</summary>
        private StepDescriptor[] _steps = [];
        /// <summary>Gets whether the pipeline is currently executing.</summary>
        private bool _running;

        /// <summary>Initializes a new instance of the ParallelModelPipeline class.</summary>
        /// <param name="client">The underlying ParallelModel client.</param>
        /// <param name="owner">The pipeline client that coordinates execution.</param>
        /// <param name="modelId">The model identifier.</param>
        /// <param name="initialDataset">The initial dataset reference, if supplied.</param>
        /// <param name="options">The configuration options for the operation.</param>
        internal ParallelModelPipeline(ParallelModelClient client, ParallelModelPipelineClient owner, Guid modelId,
            PipelineDatasetReference? initialDataset, PipelineOptions options)
        {
            if (modelId == Guid.Empty) throw new ArgumentException("Model ID must not be empty.", nameof(modelId));
            ArgumentNullException.ThrowIfNull(options);
            ArgumentNullException.ThrowIfNull(options.DatasetInspection);
            _client = client;
            _owner = owner;
            _modelId = modelId;
            _initialDataset = initialDataset is null ? null : initialDataset with
            {
                FeatureColumns = RunContext.Freeze(initialDataset.FeatureColumns)
            };
            _options = options with
            {
                DatasetInspection = options.DatasetInspection with
                {
                    ExcludedColumns = RunContext.Freeze(options.DatasetInspection.ExcludedColumns)
                },
                StepOutputKeyReferences = options.StepOutputKeyReferences is null ? null :
                new System.Collections.ObjectModel.ReadOnlyDictionary<string, string>(options.StepOutputKeyReferences.ToDictionary(x => initialDataset is null ? x.Key : ShiftLegacyKey(x.Key), x => x.Value, StringComparer.Ordinal))
            };
        }
        /// <summary>Adjusts a legacy step key to account for the dataset step.</summary>
        /// <param name="key">The Base64-encoded encryption key to validate.</param>
        /// <returns>The resulting string.</returns>
        private static string ShiftLegacyKey(string key)
        {
            int separator = key.IndexOf('-');
            return separator > 0 && int.TryParse(key[..separator], out int index) && index > 0 && index < int.MaxValue
                ? $"{index + 1:00}{key[separator..]}" : key;
        }

        /// <summary>Configures the ordered steps of the pipeline.</summary>
        /// <param name="steps">The pipeline steps to configure or validate.</param>
        /// <returns>The configured pipeline instance.</returns>
        public ParallelModelPipeline Configure(params IPipelineStep[] steps)
        {
            ArgumentNullException.ThrowIfNull(steps);
            lock (_gate)
            {
                if (_running)
                    throw new InvalidOperationException("Cannot configure a running pipeline.");
                var snapshot = steps.Select(s => s as StepDescriptor ?? throw new ArgumentException("Use registered PipelineSteps factories.", nameof(steps))).ToArray();
                if (_initialDataset is not null)
                {
                    if (snapshot.Any(step => step.Kind == PipelineStepKind.Dataset))
                        throw new ArgumentException("Create(PipelineInput, ...) already supplies a dataset source.");
                    snapshot = [(StepDescriptor)PipelineSteps.DatasetExisting(_initialDataset), .. snapshot];
                }
                Validate(snapshot);
                _steps = snapshot;
            }
            return this;
        }
        /// <summary>Executes the configured pipeline and returns its recorded outcome.</summary>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
        /// <returns>A task that returns the pipeline run result.</returns>
        public async Task<PipelineRunResult> RunAsync(PipelineCallbacks? callbacks = null, CancellationToken cancellationToken = default)
        {
            StepDescriptor[] snapshot;
            lock (_gate)
            {
                if (_running)
                    throw new InvalidOperationException("A run is already active.");
                snapshot = _steps.ToArray();
                Validate(snapshot);
                _running = true;
            }
            try
            {
                using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                if (_options.OverallTimeout is { } overall)
                    source.CancelAfter(overall);
                var ctx = new RunContext(_client, _owner, _modelId, _options, callbacks, source.Token);
                var state = PipelineExecutionStatus.Succeeded;
                try
                {
                    for (int i = 0; i < snapshot.Length; i++)
                        await ctx.ExecuteAsync(snapshot[i], i + 1).ConfigureAwait(false);
                }
                catch (Exception) { state = source.IsCancellationRequested ? PipelineExecutionStatus.Cancelled : PipelineExecutionStatus.Failed; }
                bool succeeded = state == PipelineExecutionStatus.Succeeded;
                return new(ctx.RunId, _modelId, ctx.Dataset, state, RunContext.Freeze(ctx.Steps),
                    ctx.Partitions, ctx.Model,
                    succeeded && ctx.Model is not null && _options.Mode == PipelineMode.Training && _options.ConfirmTrainingEvaluationContract, ctx.Failure)
                {
                    DatasetMetadata = ctx.DatasetMetadata,
                    Prediction = ctx.Prediction
                };
            }
            finally { lock (_gate) _running = false; }
        }
        /// <summary>Checks the configured pipeline steps and execution constraints.</summary>
        /// <param name="steps">The pipeline steps to configure or validate.</param>
        private void Validate(StepDescriptor[] steps)
        {
            if (steps.Length < 2 || steps[0].Kind != PipelineStepKind.Dataset ||
                steps.Count(step => step.Kind == PipelineStepKind.Dataset) != 1)
                throw new ArgumentException("Exactly one dataset source must be first.");
            if (steps[1].Kind != PipelineStepKind.Selection ||
                steps.Count(step => step.Kind == PipelineStepKind.Selection) != 1)
                throw new ArgumentException("Exactly one ModelSelection step must follow the dataset source.");
            int predictionCount = steps.Count(step => step.Kind == PipelineStepKind.Prediction);
            if (predictionCount > 1 || (predictionCount == 1 && steps[^1].Kind != PipelineStepKind.Prediction))
                throw new ArgumentException("Prediction is optional and must be last.");
            if (_options.Mode == PipelineMode.PreparationOnly)
            {
                if (steps.Skip(2).Any(step => step.Kind != PipelineStepKind.Transformation))
                    throw new ArgumentException("PreparationOnly permits only transformations after model selection.");
            }
            else if (_options.Mode is PipelineMode.Training or PipelineMode.DiagnosticTraining)
            {
                int trainerIndex = steps.Length - 1 - predictionCount;
                if (trainerIndex < 2 || steps[trainerIndex].Kind != PipelineStepKind.Training ||
                    steps.Skip(2).Take(trainerIndex - 2).Any(step => step.Kind != PipelineStepKind.Transformation))
                    throw new ArgumentException("Exactly one trainer must follow the transformations and precede optional prediction.");
            }
            else
                throw new ArgumentException("Unknown pipeline mode.");
            if (steps.Any(step => step.Kind == PipelineStepKind.Transformation) &&
                (_options.Mode == PipelineMode.Training || !_options.AllowIndependentPartitionFitForDiagnostics))
                throw new NotSupportedException("Existing transformation APIs fit partitions independently. Use explicit diagnostic mode for integration testing.");
        }
    }
}