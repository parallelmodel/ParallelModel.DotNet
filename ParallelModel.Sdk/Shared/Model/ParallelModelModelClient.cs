using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.Shared.Model.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ParallelModel.Sdk.Shared.Model;

public sealed class ParallelModelModelClient
{
    private const string Endpoint = "api/v1/model";
    private readonly ParallelModelClient _client;
    private static readonly JsonSerializerOptions ResponseSerializerOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    internal ParallelModelModelClient(ParallelModelClient client)
        => _client = client ?? throw new ArgumentNullException(nameof(client));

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

    private static void RequireModelId(Guid modelId)
    {
        if (modelId == Guid.Empty)
            throw new ParallelModelConfigurationException("modelId must be a non-empty UUID.");
    }
}
