using ParallelModel.Sdk.ML.Pipeline.Internal;
using ParallelModel.Sdk.ML.Pipeline.Models;

namespace ParallelModel.Sdk.ML.Pipeline
{
    public interface IPipelineStep
    {
        string Module
        {
            get;
        }
        string Algorithm
        {
            get;
        }
        PipelineStepKind Kind
        {
            get;
        }
        PipelineCallbacks? Callbacks
        {
            get;
        }
    }

    internal sealed record StepDescriptor(string Module, string Algorithm, PipelineStepKind Kind,
        PipelineCallbacks? Callbacks,
        Func<RunContext, Task> Execute) : IPipelineStep;
}