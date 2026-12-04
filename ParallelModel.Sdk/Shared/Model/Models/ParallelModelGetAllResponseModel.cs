namespace ParallelModel.Sdk.Shared.Model.Models;

/// <summary>
/// Represents the response containing a collection of models.
/// </summary>
public sealed class ParallelModelGetAllResponseModel
{
    /// <summary>
    /// Gets or sets the collection of returned models.
    /// </summary>
    public List<ParallelModelModelResponseModel> Models { get; set; } = new List<ParallelModelModelResponseModel>();
}
