namespace ParallelModel.Sdk.ML.Pipeline.Models;

/// <summary>
/// Indicates whether inference inputs are raw or already transformed.
/// </summary>
/// <remarks>
/// Transformed identifies inputs already prepared for the trained model;
/// Raw identifies inputs supplied before transformation.
/// </remarks>
public enum PipelinePredictionInputKind
{
    /// <summary>
    /// Indicates that the inference inputs have already been transformed
    /// and prepared for the trained model.
    /// </summary>
    Transformed,

    /// <summary>
    /// Indicates that the inference inputs are supplied in their raw
    /// format before transformation.
    /// </summary>
    Raw
}