namespace ParallelModel.Sdk.Shared.Model.Models;

/// <summary>
/// Specifies the environment of a model.
/// </summary>
public enum ModelEnvironment
{
    /// <summary>
    /// The development environment.
    /// </summary>
    Development = 1,
    /// <summary>
    /// The testing environment.
    /// </summary>
    Testing = 2,
    /// <summary>
    /// The staging environment.
    /// </summary>
    Staging = 3,
    /// <summary>
    /// The production environment.
    /// </summary>
    Production = 4
}
