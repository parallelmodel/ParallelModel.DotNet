using ParallelModel.Sdk.Exceptions;
using System.Text.Json;
using ParallelModel.Sdk.ML.Predict.Models.Requests;

namespace ParallelModel.Sdk.ML.Predict;

public sealed class ParallelModelPredictClient
{
    private const string InputKeyHeader = "X-ParallelModel-Encryption-Key-Input1";
    private readonly ParallelModelClient _client;

    internal ParallelModelPredictClient(ParallelModelClient client)
        => _client = client ?? throw new ArgumentNullException(nameof(client));

    public async Task<JsonElement> SendAsync<TRequest>(
        Guid modelId,
        TRequest request,
        string modelEncryptionKey,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
        where TRequest : class, IParallelModelPredictSendRequest
    {
        ArgumentNullException.ThrowIfNull(request);
        ParallelModelResponse parallelModelResponse = await _client.PostAsync(
            endpoint: ModelEndpoint(modelId),
            jsonPayload: request,
            headers: CreateHeaders(modelEncryptionKey),
            timeout: timeout,
            cancellationToken: cancellationToken).ConfigureAwait(false);
        return ParseJson(parallelModelResponse.Text);
    }

    private static JsonElement ParseJson(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static string ModelEndpoint(Guid modelId)
    {
        RequireId(modelId, nameof(modelId));
        return $"api/v1/ml/model/{modelId:D}/predict";
    }

    private static void RequireId(Guid value, string name)
    {
        if (value == Guid.Empty)
            throw new ParallelModelConfigurationException($"{name} must be a non-empty UUID.");
    }

    private static Dictionary<string, string> CreateHeaders(string modelEncryptionKey)
    {
        return new Dictionary<string, string>
        {
            [InputKeyHeader] = ValidateEncryptionKey(modelEncryptionKey, nameof(modelEncryptionKey))
        };
    }

    private static string ValidateEncryptionKey(string key, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(key))
            throw new ParallelModelConfigurationException($"{parameterName} must be a non-empty Base64 key.");
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(key);
        }
        catch (FormatException)
        {
            throw new ParallelModelConfigurationException($"{parameterName} must be valid Base64.");
        }
        if (bytes.Length != 32)
            throw new ParallelModelConfigurationException(
                $"{parameterName} must decode to exactly 32 bytes.");
        return key;
    }
}
