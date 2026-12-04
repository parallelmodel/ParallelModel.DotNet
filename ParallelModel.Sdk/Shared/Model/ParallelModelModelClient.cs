using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.Shared.Model.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Shared.Model;

/// <summary>
/// Provides model creation, retrieval, listing and deletion operations through the authentication API.
/// </summary>
public sealed class ParallelModelModelClient
{
    /// <summary>
    /// The base relative endpoint for model management requests.
    /// </summary>
    private const string Endpoint = "api/v1/model";
    /// <summary>
    /// The underlying client used to send authentication API requests.
    /// </summary>
    private readonly ParallelModelClient _client;
    /// <summary>
    /// The web-default response serializer options, including string enum conversion.
    /// </summary>
    private static readonly JsonSerializerOptions ResponseSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>
    /// Initializes a model client using the specified ParallelModel client.
    /// </summary>
    /// <param name="client">The underlying ParallelModel client.</param>
    /// <exception cref="ArgumentNullException">The client is null.</exception>
    internal ParallelModelModelClient(ParallelModelClient client)
        => _client = client ?? throw new ArgumentNullException(nameof(client));

    /// <summary>
    /// Creates a model through the authentication API.
    /// </summary>
    /// <param name="request">The model creation request.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the created model response.</returns>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
    /// <exception cref="ParallelModelResponseDecodeException">The response is empty or cannot be deserialized.</exception>
    public async Task<ParallelModelModelResponseModel> CreateAsync(
        ParallelModelCreateRequestModel request,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ParallelModelResponse parallelModelResponse = await _client.SendAuthApiAsync(
            method: HttpMethod.Post,
            endpoint: $"{Endpoint}/create",
            jsonPayload: request,
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return DeserializeResponse<ParallelModelModelResponseModel>(parallelModelResponse);
    }

    /// <summary>
    /// Retrieves the model with the specified identifier through the authentication API.
    /// </summary>
    /// <param name="modelId">The non-empty identifier of the model.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the model response.</returns>
    /// <exception cref="ParallelModelConfigurationException">The model identifier is empty.</exception>
    /// <exception cref="ParallelModelResponseDecodeException">The response is empty or cannot be deserialized.</exception>
    public async Task<ParallelModelModelResponseModel> GetAsync(
        Guid modelId,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        RequireModelId(modelId);
        ParallelModelResponse parallelModelResponse = await _client.SendAuthApiAsync(
            method: HttpMethod.Get,
            endpoint: $"{Endpoint}/get/{modelId:D}",
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return DeserializeResponse<ParallelModelModelResponseModel>(parallelModelResponse);
    }

    /// <summary>
    /// Retrieves models through the authentication API, optionally including deleted models.
    /// </summary>
    /// <param name="includeDeleted">Whether to request deleted models as well.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the model list response.</returns>
    /// <exception cref="ParallelModelResponseDecodeException">The response is empty or cannot be deserialized.</exception>
    public async Task<ParallelModelGetAllResponseModel> GetAllAsync(
        bool includeDeleted = false,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        ParallelModelResponse parallelModelResponse = await _client.SendAuthApiAsync(
            method: HttpMethod.Get,
            endpoint: $"{Endpoint}/get-all",
            query: new Dictionary<string, string?>
            {
                ["includeDeleted"] = includeDeleted ? "true" : "false"
            },
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return DeserializeResponse<ParallelModelGetAllResponseModel>(parallelModelResponse);
    }

    /// <summary>
    /// Sends a request to delete the specified model through the authentication API.
    /// </summary>
    /// <param name="modelId">The non-empty identifier of the model.</param>
    /// <param name="timeout">The optional timeout for the operation.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task containing the deletion response.</returns>
    /// <exception cref="ParallelModelConfigurationException">The model identifier is empty.</exception>
    public Task<ParallelModelResponse> DeleteAsync(
        Guid modelId,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        RequireModelId(modelId);
        return _client.SendAuthApiAsync(
            method: HttpMethod.Delete,
            endpoint: $"{Endpoint}/delete/{modelId:D}",
            timeout: timeout,
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Deserializes a model API response using the configured JSON serializer options.
    /// </summary>
    /// <typeparam name="TResponse">The reference type of the expected response.</typeparam>
    /// <param name="parallelModelResponse">The response returned by the model API.</param>
    /// <returns>The deserialized response data.</returns>
    /// <exception cref="ParallelModelResponseDecodeException">The response data is empty or JSON deserialization fails.</exception>
    private static TResponse DeserializeResponse<TResponse>(ParallelModelResponse parallelModelResponse)
        where TResponse : class
    {
        try
        {
            return parallelModelResponse.AsTyped<TResponse>(ResponseSerializerOptions).Data
                ?? throw new ParallelModelResponseDecodeException("Model API returned an empty response.");
        }
        catch (JsonException exception)
        {
            throw new ParallelModelResponseDecodeException("Unable to deserialize the Model API response.", exception);
        }
    }

    /// <summary>
    /// Ensures that the model identifier is not empty.
    /// </summary>
    /// <param name="modelId">The non-empty identifier of the model.</param>
    /// <exception cref="ParallelModelConfigurationException">The model identifier is empty.</exception>
    private static void RequireModelId(Guid modelId)
    {
        if (modelId == Guid.Empty)
            throw new ParallelModelConfigurationException("modelId must be a non-empty UUID.");
    }
}
