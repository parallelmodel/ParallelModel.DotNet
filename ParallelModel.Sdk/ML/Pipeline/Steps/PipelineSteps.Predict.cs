using ParallelModel.Sdk.ML.Pipeline.Internal;
using ParallelModel.Sdk.ML.Pipeline.Models;
using System.Text.Json;

namespace ParallelModel.Sdk.ML.Pipeline;

public static partial class PipelineSteps
{
    public static IPipelineStep Predict(string inferenceType, IReadOnlyList<double> inputValues,
        PipelinePredictionInputKind inputKind = PipelinePredictionInputKind.Transformed,
        PipelineCallbacks? callbacks = null, int requestTimeoutSeconds = 200)
    {
        ArgumentNullException.ThrowIfNull(inputValues);
        return PredictRows(inferenceType, [inputValues.Select(value => JsonSerializer.SerializeToElement(value)).ToArray()],
            inputKind, callbacks, requestTimeoutSeconds);
    }

    public static IPipelineStep PredictRows(string inferenceType, IReadOnlyList<IReadOnlyList<JsonElement>> inputRows,
        PipelinePredictionInputKind inputKind = PipelinePredictionInputKind.Transformed,
        PipelineCallbacks? callbacks = null, int requestTimeoutSeconds = 200)
    {
        ArgumentNullException.ThrowIfNull(inputRows);
        if (inferenceType is not ("Auto" or "Predict" or "PredictProba" or "DecisionFunction" or "Transform"))
            throw new ArgumentException("Unsupported inference type.", nameof(inferenceType));
        if (requestTimeoutSeconds is < 1 or > 3600) throw new ArgumentOutOfRangeException(nameof(requestTimeoutSeconds));
        if (inputKind is not (PipelinePredictionInputKind.Raw or PipelinePredictionInputKind.Transformed))
            throw new ArgumentOutOfRangeException(nameof(inputKind));
        if (inputRows.Count == 0) throw new ArgumentException("At least one prediction row is required.", nameof(inputRows));
        var rows = inputRows.Select(row => row.Select(value => value.Clone()).ToArray()).ToArray();
        return new StepDescriptor("Predict", inferenceType, PipelineStepKind.Prediction, callbacks,
            context => PipelinePredictionExecutor.ExecuteAsync(context, inferenceType, rows, inputKind, requestTimeoutSeconds));
    }
}
