using ParallelModel.Sdk.ML.Pipeline.Internal;
using ParallelModel.Sdk.ML.Pipeline.Models;

namespace ParallelModel.Sdk.ML.Pipeline
{
    /// <summary>Describes a configurable pipeline step.</summary>
    public interface IPipelineStep
    {
        /// <summary>Gets the identifier of the pipeline module.</summary>
        string Module
        {
            get;
        }
        /// <summary>Gets the algorithm selection for the estimator.</summary>
        string Algorithm
        {
            get;
        }
        /// <summary>Gets the category of the pipeline step.</summary>
        PipelineStepKind Kind
        {
            get;
        }
        /// <summary>Gets the optional callbacks associated with the step.</summary>
        PipelineCallbacks? Callbacks
        {
            get;
        }
    }

    /// <summary>Stores the configuration and execution delegate of a pipeline step.</summary>
    /// <param name="Module">The identifier of the pipeline module.</param>
    /// <param name="Algorithm">The algorithm selection for the estimator.</param>
    /// <param name="Kind">The category of the pipeline step.</param>
    /// <param name="Callbacks">Optional callbacks associated with the step.</param>
    /// <param name="Execute">The delegate that executes the configured step.</param>
    internal sealed record StepDescriptor(string Module, string Algorithm, PipelineStepKind Kind,
        PipelineCallbacks? Callbacks,
        Func<RunContext, Task> Execute) : IPipelineStep;
}