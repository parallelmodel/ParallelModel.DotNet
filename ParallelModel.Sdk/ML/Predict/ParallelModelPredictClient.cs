using ParallelModel.Sdk.Exceptions;
using System.Text.Json;
using ParallelModel.Sdk.ML.Predict.Models.Requests;

namespace ParallelModel.Sdk.ML.Predict;

/// <summary>Submits inference requests for a trained model through the ParallelModel API.</summary>
public sealed class ParallelModelPredictClient
{
    /// <summary>HTTP header name for the first input encryption key.</summary>
    private const string InputKeyHeader = "X-ParallelModel-Encryption-Key-Input1";
    /// <summary>Underlying ParallelModel client used to send requests.</summary>
    private readonly ParallelModelClient _client;

    /// <summary>Initializes a new instance of the ParallelModelPredictClient class.</summary>
    /// <param name="client">The underlying ParallelModel client.</param>
    /// <exception cref="ArgumentNullException">The client is null.</exception>
    internal ParallelModelPredictClient(ParallelModelClient client)
        => _client = client ?? throw new ArgumentNullException(nameof(client));

    /// <summary>Submits an inference request using the specified trained model.</summary>
    /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
    /// <param name="modelId">The model identifier.</param>
    /// <param name="request">The inference request containing the model and feature values.</param>
    /// <param name="modelEncryptionKey">The encryption key for the trained model blob.</param>
    /// <param name="timeout">An optional timeout for the API request.</param>
    /// <param name="cancellationToken">A token used to cancel the asynchronous operation.</param>
    /// <returns>A task that returns the API response.</returns>
    /// <exception cref="ArgumentNullException">The request is null.</exception>
    /// <exception cref="ParallelModelConfigurationException">A required configuration value or identifier is invalid.</exception>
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

    /// <summary>Parses the JSON response into the declared return type.</summary>
    /// <param name="json">The JSON payload to parse.</param>
    /// <returns>The parsed response.</returns>
    private static JsonElement ParseJson(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    /// <summary>Constructs the model-scoped job endpoint.</summary>
    /// <param name="modelId">The model identifier.</param>
    /// <returns>The relative endpoint path.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required configuration value or identifier is invalid.</exception>
    private static string ModelEndpoint(Guid modelId)
    {
        RequireId(modelId, nameof(modelId));
        return $"api/v1/ml/model/{modelId:D}/predict";
    }

    /// <summary>Checks that the supplied identifier is not empty.</summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="name">The name of the parameter being validated.</param>
    /// <exception cref="ParallelModelConfigurationException">A required configuration value or identifier is invalid.</exception>
    private static void RequireId(Guid value, string name)
    {
        if (value == Guid.Empty)
            throw new ParallelModelConfigurationException($"{name} must be a non-empty UUID.");
    }

    /// <summary>Constructs the request header for the model encryption key.</summary>
    /// <param name="modelEncryptionKey">The encryption key for the trained model blob.</param>
    /// <returns>The request header dictionary.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required configuration value or identifier is invalid.</exception>
    private static Dictionary<string, string> CreateHeaders(string modelEncryptionKey)
    {
        return new Dictionary<string, string>
        {
            [InputKeyHeader] = ValidateEncryptionKey(modelEncryptionKey, nameof(modelEncryptionKey))
        };
    }

    /// <summary>Checks that the supplied key is valid Base64 and decodes to exactly 32 bytes.</summary>
    /// <param name="key">The Base64-encoded encryption key to validate.</param>
    /// <param name="parameterName">The name of the encryption key parameter.</param>
    /// <returns>The original validated encryption key.</returns>
    /// <exception cref="ParallelModelConfigurationException">A required configuration value or identifier is invalid.</exception>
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
