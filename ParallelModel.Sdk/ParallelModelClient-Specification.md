# ParallelModelClient SDK specification

**Module:** SDK root client and shared HTTP transport  
**Namespace:** `ParallelModel.Sdk`  
**Class:** `ParallelModelClient`  
**Primary source:** `ParallelModelClient.cs` (738 lines)  
**Status:** Source-derived reference; no compilation or live API verification performed.

## 1. Purpose and scope

`ParallelModelClient` is the sealed, disposable entry point for the C# SDK. It owns or receives an HTTP client, creates an authentication component, exposes specialized resource and machine learning clients, and provides authenticated HTTP request methods. It is a facade and transport coordinator, not an ML training implementation.

This specification describes the supplied implementation rather than proposing a new API. Supporting details are taken from the previously supplied `Authentication(1).zip`, `Exceptions.zip`, `Shared.zip`, `ParallelModelResponse.cs`, `ParallelModelResponse.Typed(1).cs` and `ParallelModelResponseExtensions.cs`. These are separate source snapshots; their compatibility with the current root file has not been compiled. Examples are illustrative and not executed. No source files are modified.

## 2. Architecture

```mermaid
flowchart TD
    App[Application] --> Client[ParallelModelClient]
    Client --> Auth[DefaultParallelModelAuthentication]
    Client --> Shared[Model and Blob clients]
    Client --> ML[ML and Pipeline clients]
    Client --> Public[Public HTTP methods]
    Shared --> Transport[Shared HTTP transport]
    ML --> Transport
    Public --> Transport
    Auth --> AuthAPI[Auth API]
    Transport --> AuthAPI
    Transport --> CoreAPI[Core API]
    Transport --> Response[Response or SDK exception]
```

```csharp
public sealed class ParallelModelClient : IDisposable
```

- The root constructor eagerly creates every exposed specialized client; consumers do not need to instantiate them individually.
- All specialized clients receive the same root client instance.
- The root and authentication component share the same `HttpClient` instance.
- Authentication is not explicitly invoked by the constructor. Token acquisition occurs through `AuthenticateAsync` or through the request path.
- There is no public setter for the exposed client properties.

## 3. Initialization and configuration

### 3.1 Constructor

```csharp
public ParallelModelClient(
    DefaultParallelModelAuthenticationOptions defaultParallelModelAuthenticationOptions,
    HttpClient? httpClient = null,
    TimeProvider? timeProvider = null)
```

| Parameter | Required | Behaviour |
|---|---|---|
| `defaultParallelModelAuthenticationOptions` | Yes | Non-null options; copied into a new options object and validated before client creation. |
| `httpClient` | No | External client when supplied; otherwise creates and owns a new `HttpClient`. |
| `timeProvider` | No | Passed to authentication; defaults to `TimeProvider.System`. |

Construction order: reject null options → copy settings → validate settings → assign HTTP client and ownership → construct authentication → construct resource and ML clients.

### 3.2 Options

Defaults and validation in this table are from the earlier `DefaultParallelModelAuthenticationOptions.cs` in `Authentication(1).zip`; the copied column is verified against the current root constructor.

| Option | Type | Default in supplied options class | Copied by root | Validation / meaning |
|---|---|---|---|---|
| `GrantType` | `string` | `client_credentials` | No | Retains new options object's default; the root does not copy a custom grant type. |
| `Region` | `string` | Empty | Yes | Required, non-whitespace; applied to the region header. |
| `ClientId` | `string` | Empty | Yes | Required, non-whitespace. |
| `ClientSecret` | `string` | Empty | Yes | Required, non-whitespace. |
| `AuthBaseUri` | `Uri` | `https://api.parallelmodel.io/auth/` | Yes | Absolute HTTP(S), no credentials, query or fragment. |
| `CoreBaseUri` | `Uri` | `https://api.parallelmodel.io/core/` | Yes | Same validation as Auth base URI. |
| `Timeout` | `TimeSpan` | 30 seconds | Yes | Positive and at most 30 days. |
| `MaxRetries` | `int` | 3 | Yes | 0–10; authentication transport retry setting, not the root API attempt count. |
| `AutoRefreshToken` | `bool` | `true` | Yes | Selects proactive cached-token refresh threshold in authentication. |
| `RetryOnUnauthorized` | `bool` | `true` | Yes | Permits one retry of a rejected API request after token refresh. |
| `RefreshBeforeExpiry` | `TimeSpan` | 1 minute | Yes | Used by the authentication component; no explicit validation in the supplied options class. |

The caller's options object is not retained; later changes to that object do not update the copied configuration. `Region` reads from the internal copy. The root does not assign `HttpClient.Timeout` or modify its default request headers.

### 3.3 Basic configuration example

The following snippets assume a project already referencing the SDK. Replace example IDs and endpoint values with actual configuration. Store credentials in environment variables or a secret store, never in committed source files.

```csharp
using ParallelModel.Sdk;
using ParallelModel.Sdk.Authentication;

DefaultParallelModelAuthenticationOptions options = new()
{
    Region = "uk1",
    ClientId = Environment.GetEnvironmentVariable("PARALLELMODEL_CLIENT_ID")
        ?? throw new InvalidOperationException("Missing client ID."),
    ClientSecret = Environment.GetEnvironmentVariable("PARALLELMODEL_CLIENT_SECRET")
        ?? throw new InvalidOperationException("Missing client secret."),
    AuthBaseUri = new Uri("https://api.parallelmodel.io/auth/"),
    CoreBaseUri = new Uri("https://api.parallelmodel.io/core/"),
    Timeout = TimeSpan.FromSeconds(60),
    RetryOnUnauthorized = true,
    AutoRefreshToken = true
};

using ParallelModelClient client = new ParallelModelClient(options);

string accessToken = await client.AuthenticateAsync();
// Do not log accessToken or ClientSecret.
```

## 4. Exposed properties and module registration

All properties below are public and read-only. The exact lower-case name `defaultParallelModelAuthentication` is preserved as declared.

| Property | Type | Description |
|---|---|---|
| `Region` | `string` | Gets the configured ParallelModel region sent with API requests. |
| `defaultParallelModelAuthentication` | `DefaultParallelModelAuthentication` | Gets the authentication component used to obtain and refresh access tokens. |
| `ModelClient` | `ParallelModelModelClient` | Gets the client for managing ParallelModel model resources. |
| `BlobClient` | `ParallelModelBlobClient` | Gets the client for managing blob storage resources. |
| `DatasetClient` | `ParallelModelDatasetClient` | Gets the client for generating and managing datasets. |
| `ModelSelectionClient` | `ParallelModelModelSelectionClient` | Gets the client for dataset splitting, cross-validation and model selection. |
| `ImputeClient` | `ParallelModelImputeClient` | Gets the client for handling missing values through imputation. |
| `PreprocessingClient` | `ParallelModelPreprocessingClient` | Gets the client for preprocessing datasets. |
| `FeatureExtractionClient` | `ParallelModelFeatureExtractionClient` | Gets the client for extracting features from input data. |
| `FeatureSelectionClient` | `ParallelModelFeatureSelectionClient` | Gets the client for selecting relevant input features. |
| `SvmClient` | `ParallelModelSvmClient` | Gets the client for support vector machine operations. |
| `TreeClient` | `ParallelModelTreeClient` | Gets the client for decision tree and extra-tree operations. |
| `NeighborsClient` | `ParallelModelNeighborsClient` | Gets the client for nearest-neighbor operations. |
| `ClusterClient` | `ParallelModelClusterClient` | Gets the client for clustering operations. |
| `DecompositionClient` | `ParallelModelDecompositionClient` | Gets the client for decomposition and dimensionality reduction. |
| `EnsembleClient` | `ParallelModelEnsembleClient` | Gets the client for ensemble learning operations. |
| `GaussianProcessClient` | `ParallelModelGaussianProcessClient` | Gets the client for Gaussian process operations. |
| `IsotonicClient` | `ParallelModelIsotonicClient` | Gets the client for isotonic regression operations. |
| `KernelRidgeClient` | `ParallelModelKernelRidgeClient` | Gets the client for kernel ridge regression operations. |
| `LinearModelClient` | `ParallelModelLinearModelClient` | Gets the client for linear model operations. |
| `NaiveBayesClient` | `ParallelModelNaiveBayesClient` | Gets the client for naive Bayes operations. |
| `NeuralNetworkClient` | `ParallelModelNeuralNetworkClient` | Gets the client for neural network operations. |
| `RandomProjectionClient` | `ParallelModelRandomProjectionClient` | Gets the client for random projection operations. |
| `PredictClient` | `ParallelModelPredictClient` | Gets the client for running inference with trained models. |
| `PipelineClient` | `ParallelModelPipelineClient` | Gets the client for constructing and running machine learning pipelines. |

### 4.1 Using the specialized clients

```csharp
// Assumes an initialized ParallelModelClient client.
ParallelModelModelClient modelClient = client.ModelClient;
ParallelModelDatasetClient datasetClient = client.DatasetClient;
ParallelModelTreeClient treeClient = client.TreeClient;
ParallelModelPredictClient predictClient = client.PredictClient;
ParallelModelPipelineClient pipelineClient = client.PipelineClient;
```

Import the corresponding `ParallelModel.Sdk.Shared.Model`, `ParallelModel.Sdk.ML.Dataset`, `ParallelModel.Sdk.ML.Tree`, `ParallelModel.Sdk.ML.Predict` and `ParallelModel.Sdk.ML.Pipeline` namespaces when using these explicit types. Module-specific signatures, payloads, artifacts and algorithm parameters belong in their individual specifications.

## 5. Public API reference

The root exposes eight public methods (excluding the constructor and inherited object methods). All six public HTTP request methods target the Core API.

| Method | HTTP method | Return type | Destination |
|---|---|---|---|
| `AuthenticateAsync` | Delegated | `Task<string>` | Authentication component |
| `GetAsync` | GET | `Task<ParallelModelResponse>` | Core |
| `PostAsync` | POST | `Task<ParallelModelResponse>` | Core |
| `PutAsync` | PUT | `Task<ParallelModelResponse>` | Core |
| `DeleteAsync` | DELETE | `Task<ParallelModelResponse>` | Core |
| `SendAsync` | Caller supplied | `Task<ParallelModelResponse>` | Core |
| `SendContentAsync` | Caller supplied | `Task<ParallelModelResponse>` | Core |
| `Dispose` | — | `void` | Local resource cleanup |

### 5.1 `AuthenticateAsync`

Authenticates with ParallelModel through the configured authentication component.

```csharp
public Task<string> AuthenticateAsync(
    CancellationToken cancellationToken = default)
```

| Parameter | Description |
|---|---|
| `cancellationToken` | The cancellation token used to cancel the operation. |

**Returns:** A task that returns the access token.

### 5.2 `GetAsync`

Sends an authenticated HTTP GET request to the Core API.

```csharp
public Task<ParallelModelResponse> GetAsync(
    string endpoint,
    IReadOnlyDictionary<string, string?>? query = null,
    IReadOnlyDictionary<string, string>? headers = null,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
```

| Parameter | Description |
|---|---|
| `endpoint` | The relative endpoint path within the target API. |
| `query` | Optional query parameters to append to the request URI. |
| `headers` | Optional request headers. Authorization and X-ParallelModel-Region are managed by the client. |
| `timeout` | The optional request timeout; when omitted, the configured timeout is used. |
| `cancellationToken` | The cancellation token used to cancel the operation. |

**Returns:** A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.

### 5.3 `PostAsync`

Sends an authenticated HTTP POST request to the Core API with an optional JSON payload.

```csharp
public Task<ParallelModelResponse> PostAsync(
    string endpoint,
    object? jsonPayload = null,
    IReadOnlyDictionary<string, string?>? query = null,
    IReadOnlyDictionary<string, string>? headers = null,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
```

| Parameter | Description |
|---|---|
| `endpoint` | The relative endpoint path within the target API. |
| `jsonPayload` | The optional request payload to serialize as JSON. |
| `query` | Optional query parameters to append to the request URI. |
| `headers` | Optional request headers. Authorization and X-ParallelModel-Region are managed by the client. |
| `timeout` | The optional request timeout; when omitted, the configured timeout is used. |
| `cancellationToken` | The cancellation token used to cancel the operation. |

**Returns:** A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.

### 5.4 `PutAsync`

Sends an authenticated HTTP PUT request to the Core API with an optional JSON payload.

```csharp
public Task<ParallelModelResponse> PutAsync(
    string endpoint,
    object? jsonPayload = null,
    IReadOnlyDictionary<string, string?>? query = null,
    IReadOnlyDictionary<string, string>? headers = null,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
```

| Parameter | Description |
|---|---|
| `endpoint` | The relative endpoint path within the target API. |
| `jsonPayload` | The optional request payload to serialize as JSON. |
| `query` | Optional query parameters to append to the request URI. |
| `headers` | Optional request headers. Authorization and X-ParallelModel-Region are managed by the client. |
| `timeout` | The optional request timeout; when omitted, the configured timeout is used. |
| `cancellationToken` | The cancellation token used to cancel the operation. |

**Returns:** A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.

### 5.5 `DeleteAsync`

Sends an authenticated HTTP DELETE request to the Core API with an optional JSON payload.

```csharp
public Task<ParallelModelResponse> DeleteAsync(
    string endpoint,
    object? jsonPayload = null,
    IReadOnlyDictionary<string, string?>? query = null,
    IReadOnlyDictionary<string, string>? headers = null,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
```

| Parameter | Description |
|---|---|
| `endpoint` | The relative endpoint path within the target API. |
| `jsonPayload` | The optional request payload to serialize as JSON. |
| `query` | Optional query parameters to append to the request URI. |
| `headers` | Optional request headers. Authorization and X-ParallelModel-Region are managed by the client. |
| `timeout` | The optional request timeout; when omitted, the configured timeout is used. |
| `cancellationToken` | The cancellation token used to cancel the operation. |

**Returns:** A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.

### 5.6 `SendAsync`

Sends an authenticated request to the Core API, serializing the supplied payload as JSON when present.

```csharp
public Task<ParallelModelResponse> SendAsync(
    HttpMethod method,
    string endpoint,
    object? jsonPayload = null,
    IReadOnlyDictionary<string, string?>? query = null,
    IReadOnlyDictionary<string, string>? headers = null,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
```

| Parameter | Description |
|---|---|
| `method` | The HTTP method to use for the request. |
| `endpoint` | The relative endpoint path within the target API. |
| `jsonPayload` | The optional request payload to serialize as JSON. |
| `query` | Optional query parameters to append to the request URI. |
| `headers` | Optional request headers. Authorization and X-ParallelModel-Region are managed by the client. |
| `timeout` | The optional request timeout; when omitted, the configured timeout is used. |
| `cancellationToken` | The cancellation token used to cancel the operation. |

**Returns:** A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.

### 5.7 `SendContentAsync`

Sends an authenticated request with caller-provided HTTP content to the Core API.

```csharp
public Task<ParallelModelResponse> SendContentAsync(
    HttpMethod method,
    string endpoint,
    Func<HttpContent?>? contentFactory,
    IReadOnlyDictionary<string, string?>? query = null,
    IReadOnlyDictionary<string, string>? headers = null,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
```

| Parameter | Description |
|---|---|
| `method` | The HTTP method to use for the request. |
| `endpoint` | The relative endpoint path within the target API. |
| `contentFactory` | A factory that creates fresh HTTP content for each request attempt, or null when no content is required. |
| `query` | Optional query parameters to append to the request URI. |
| `headers` | Optional request headers. Authorization and X-ParallelModel-Region are managed by the client. |
| `timeout` | The optional request timeout; when omitted, the configured timeout is used. |
| `cancellationToken` | The cancellation token used to cancel the operation. |

**Returns:** A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.

**Remarks:** The content factory is invoked for each request attempt; it must provide fresh content if the request is retried.

### 5.8 `Dispose`

Disposes the HTTP client if it was created by this instance; externally supplied HTTP clients are left undisposed.

```csharp
public void Dispose()
```

## 6. Auth API versus Core API routing

| Entry point | Base URI option | Diagnostic label | Access |
|---|---|---|---|
| `GetAsync`, `PostAsync`, `PutAsync`, `DeleteAsync` | `CoreBaseUri` | `Core` | Public |
| `SendAsync`, `SendContentAsync` | `CoreBaseUri` | `Core` | Public |
| `SendCoreAsync` | `CoreBaseUri` | `Core` | Internal |
| `SendAuthApiAsync` | `AuthBaseUri` | `Auth` | Internal |
| Authentication's own `SendAuthAsync` | `AuthBaseUri` | OAuth diagnostics | Private in authentication component |

Public request methods do not select the API based on the endpoint string. For example, calling `PostAsync("api/v1/model/create", ...)` targets the **Core** API even if that path belongs to the Auth API. Use `ModelClient` for model management rather than the root's public HTTP methods.

The earlier `Shared.zip` model client explicitly routes these operations through `SendAuthApiAsync`:

| Model client method | HTTP | Auth-relative path |
|---|---|---|
| `CreateAsync` | POST | `api/v1/model/create` |
| `GetAsync` | GET | `api/v1/model/get/{modelId:D}` |
| `GetAllAsync` | GET | `api/v1/model/get-all` |
| `DeleteAsync` | DELETE | `api/v1/model/delete/{modelId:D}` |

Example:

```csharp
// Routes to Auth, not Core.
ParallelModelGetAllResponseModel models =
    await client.ModelClient.GetAllAsync(includeDeleted: false);
```

Import `ParallelModel.Sdk.Shared.Model.Models` for the response type. With default base URIs, the expected URL for this call is `https://api.parallelmodel.io/auth/api/v1/model/get-all?includeDeleted=false`. Server route availability is not verified here.

## 7. Authentication and token lifecycle

### 7.1 Root behaviour

`AuthenticateAsync` delegates directly to `defaultParallelModelAuthentication.AuthenticateAsync`. Every request through `SendApiAsync` obtains a token using `GetTokenAsync` before entering the request-attempt loop. The root never uses a caller-supplied `Authorization` header for this transport.

```mermaid
sequenceDiagram
    participant App as Application
    participant C as ParallelModelClient
    participant A as Authentication
    participant API as Target API
    App->>C: SendAsync or specialized operation
    C->>A: GetTokenAsync
    A-->>C: Cached or newly issued token
    C->>API: Request with bearer token and region
    alt HTTP 401 and retry enabled
        API-->>C: Unauthorized
        C->>A: RefreshIfRejectedAsync
        A-->>C: Replacement token
        C->>API: New request with fresh content
    end
    API-->>C: Final response
    C-->>App: Response or exception
```

### 7.2 Supporting authentication snapshot

The earlier authentication implementation exposes `GetScopesAsync`, `AuthenticateAsync`, `GetTokenAsync`, `RefreshAsync` and `RefreshIfRejectedAsync`. It uses a semaphore and cached token state to coordinate token issuance.

- `AuthenticateAsync` calls `RefreshAsync`, which explicitly issues a token rather than merely returning the cached value.
- `GetTokenAsync` checks the cached token, acquires a semaphore if necessary, then rechecks before issuing a token.
- `RefreshIfRejectedAsync` may reuse a different, still-valid token already issued by another caller; otherwise it issues another token.
- `AutoRefreshToken` chooses the proactive refresh threshold versus the safety-adjusted expiry. It does not disable token renewal after expiry.

The supplied authentication snapshot uses these Auth API endpoints:

| HTTP | Relative path | Purpose |
|---|---|---|
| GET | `api/v1/scope/getall` | Fetch and validate scope records. |
| POST | `api/v1/authorization/exchange` | Submit form-encoded token request. |

Token form fields are `grant_type`, `client_id`, `client_secret` and `scope`. The source fetches available scopes but currently sends the hard-coded scope string `shared.blob.delete shared.blob.download shared.blob.read shared.blob.upload shared.blob.write shared.health.read`; the dynamic scope join is commented out. Do not assume that discovered ML scopes are automatically requested by this snapshot.

A token response must be a JSON object with a non-blank `access_token`, a case-insensitive `Bearer` token type and positive `expires_in`. The supplied code caps the lifetime at 365 days and calculates:

```text
seconds = min(expires_in, 365 * 24 * 60 * 60)
safety = min(30, seconds * 0.1)
proactive = min(RefreshBeforeExpiry.TotalSeconds, seconds * 0.5)
refreshMargin = max(safety, proactive)
ExpiresAt = receivedAt + seconds - safety
RefreshAt = receivedAt + seconds - refreshMargin
```

These implementation details are from the earlier authentication archive, not from the root class alone. The injected time provider controls authentication timestamps and retry-date calculations; it does not replace the root's `CancelAfter` timer.

## 8. Endpoint construction and query parameters

`BuildApiUri` joins the configured base URI and relative endpoint. It rejects null/blank paths, paths beginning with `//`, paths containing `://`, backslashes, `#`, or exact `.` / `..` segments when split on `/` and `?`.

| Input | Behaviour |
|---|---|
| `api/v1/example` | Accepted by the local path checks. |
| `/api/v1/example` | Leading slash trimmed. |
| `api/v1/example?existing=1` | Existing query preserved. |
| `https://example.com/api` | Rejected. |
| `//example.com/api` | Rejected. |
| `api/../example` | Rejected. |
| `api/example#section` | Rejected. |
| Blank or whitespace | Rejected. |

The checks are literal string checks; this is not a claim of comprehensive URL security or server-side route validation. Query keys and values supplied via the dictionary are escaped with `Uri.EscapeDataString`. A null query value becomes an empty string, not an omitted parameter. Existing query parameters are concatenated with new parameters; duplicate names are not deduplicated.

Example using an illustrative, not verified endpoint:

```csharp
Dictionary<string, string?> query = new()
{
    ["name"] = "training data",
    ["filter"] = null
};
ParallelModelResponse response = await client.GetAsync(
    "api/v1/example?limit=10", query: query);
```

Expected constructed URL with the default Core base URI:

```text
https://api.parallelmodel.io/core/api/v1/example?limit=10&name=training%20data&filter=
```

## 9. HTTP headers and request bodies

| Header | Root behaviour |
|---|---|
| `Accept` | Starts as `application/json`; if the caller supplies an Accept key (case-insensitive), the default request Accept is cleared and the provided value is attempted. |
| `Authorization` | Set to `Bearer {token}` on every attempt. Caller-provided value ignored. |
| `X-ParallelModel-Region` | Set from `Region` on every attempt. Caller-provided value ignored. |
| `Content-Type` | JSON payloads use `application/json` with UTF-8 via `StringContent`; custom content controls its own content headers. |
| Other request headers | Added with `TryAddWithoutValidation`; the return value is not checked. |

These rules describe headers on the constructed `HttpRequestMessage`; externally configured HTTP client handlers and defaults can influence the wire request. Content-specific headers should be configured on `HttpContent`, rather than relying on the request header dictionary.

`SendAsync` serializes a non-null object once using `JsonSerializer.Serialize(jsonPayload)` with default serializer options. It does not apply a global web/camel-case naming policy or configurable serializer options. A null payload produces no request content; it does not send the JSON literal `null`. The serializer respects the object's own serialization attributes. Passing a JSON string as `jsonPayload` serializes that string as JSON, rather than treating it as an already encoded JSON document.

`SendContentAsync` accepts `Func<HttpContent?>?` to support arbitrary content. The factory is invoked on every HTTP attempt, so each invocation should produce a new content instance. The per-attempt request owns and disposes its assigned content. Do not return an already disposed or reused content object.

### 9.1 JSON request example

`api/v1/example` is only an illustrative endpoint; replace it with a documented Core route.

```csharp
ParallelModelResponse response = await client.PostAsync(
    endpoint: "api/v1/example",
    jsonPayload: new { name = "example", enabled = true },
    timeout: TimeSpan.FromSeconds(60));
```

### 9.2 Pre-serialized JSON example

```csharp
string json = "{\"name\":\"example\"}";
ParallelModelResponse response = await client.SendContentAsync(
    HttpMethod.Post,
    "api/v1/example",
    contentFactory: () => new StringContent(json, Encoding.UTF8, "application/json"));
```

Import `System.Text` and `System.Net.Http` if they are not already available. Use the specialized clients for real blob or job operations because they implement their module-specific routes and required headers.

## 10. Timeouts, cancellation and retries

### 10.1 Timeout scope

`CreateTimeoutToken` selects the per-call timeout or the configured default, validates it, creates a linked token source and schedules `CancelAfter`.

The linked token is used by the buffered request path for token acquisition, API send, optional 401 refresh and retry, and response body reading. It is disposed at the end of `SendApiContentAsync`. The JSON serialization and final synchronous response parsing do not themselves accept a cancellation token. The supplied `HttpClient` may impose its own timeout as well; the SDK does not override it.

The internal `SendCoreAsync` directly forwards a cancellation token to `SendApiAsync` without creating a linked timeout source. Internal consumers requiring a bounded download must manage the token and response lifetime themselves.

```csharp
using CancellationTokenSource cancellation = new CancellationTokenSource();
cancellation.CancelAfter(TimeSpan.FromSeconds(20));

ParallelModelResponse response = await client.GetAsync(
    "api/v1/example",
    timeout: TimeSpan.FromSeconds(60),
    cancellationToken: cancellation.Token);
```

### 10.2 API retry policy

| Condition | Behaviour in root API transport |
|---|---|
| Retry disabled | At most one API request attempt. |
| Retry enabled | At most two API request attempts. |
| First HTTP 401 and retry enabled | Dispose response, refresh rejected token, construct and send new request. |
| Second HTTP 401 | Convert to SDK API exception; no third attempt. |
| HTTP 403, 404, 408, 429 or 5xx | No root retry; convert non-success response to SDK exception. |
| `HttpRequestException` from HTTP send | Wrap in `ParallelModelTransportException`; no root retry. |
| Cancellation | Propagates from asynchronous operations unless separately handled by authentication. |

`MaxRetries` does not control this root loop. No generic exponential backoff, `Retry-After` sleep, idempotency check or automatic retry of transient API statuses is implemented here. A custom externally supplied HTTP handler may introduce additional behaviour outside this class. For mutation requests, callers should consider duplicate-operation risk before introducing further retries.

### 10.3 Authentication retry policy (supporting archive)

The earlier authentication transport uses `MaxRetries` additional attempts after the initial attempt for eligible transport errors and HTTP 408, 429, 500, 502, 503 and 504. It observes positive `Retry-After` delta or future date values; otherwise it delays `min(5000, 500 * 2^retryCount)` milliseconds. This is separate from the one-time API 401 retry. Authentication creates its own timeout token sources for scope discovery and token exchange.

## 11. Response handling and data contracts

The buffered transport uses `HttpCompletionOption.ResponseHeadersRead` during HTTP send, but subsequently reads the complete response body as a string before returning. It parses a non-empty body as JSON and clones the root `JsonElement`, allowing the temporary `JsonDocument` to be disposed.

| Response body | Result |
|---|---|
| Empty body | `Data = null`; `Text` is the body string. |
| Valid JSON object, array, scalar or literal `null` | `Data` contains a cloned `JsonElement` with its corresponding value kind. |
| Invalid JSON with media type containing `json` | Throws `ParallelModelResponseDecodeException`. |
| Invalid JSON without JSON media type | `Data = null`; preserves original `Text`. |
| `HttpRequestException` while reading body | Throws `ParallelModelTransportException`. |

Response and content headers are combined into a case-insensitive dictionary. Multi-value headers are joined with `", "`; content headers are assigned after response headers and therefore replace same-name entries. The response message and timeout token source are disposed by the buffered transport.

### 11.1 Untyped response

From the earlier `ParallelModelResponse.cs` source:

```csharp
public sealed record ParallelModelResponse(
    HttpStatusCode StatusCode,
    JsonElement? Data,
    string Text,
    IReadOnlyDictionary<string, string> Headers)
{
    public bool Ok => (int)StatusCode is >= 200 and < 300;
    public int StatusCodeNumber => (int)StatusCode;
}
```

| Member | Meaning |
|---|---|
| `StatusCode` | HTTP status enum. |
| `Data` | Optional parsed JSON element. |
| `Text` | Raw decoded response body string. |
| `Headers` | Response and content headers. |
| `Ok` | True for 200–299. |
| `StatusCodeNumber` | Numeric status code. |

Non-success API responses normally throw before this record is constructed. The `Ok` property is therefore not a substitute for exception handling. A successful HTTP response does not guarantee a completed ML job or semantic success of its payload.

### 11.2 Typed response conversion

The earlier `ParallelModelResponse.Typed(1).cs` defines `ParallelModelResponse<TData>` with the same status, text and header members and a `TData? Data` property, constrained to reference types (`where TData : class`).

The extension signature from `ParallelModelResponseExtensions.cs` is:

```csharp
public static ParallelModelResponse<TData> AsTyped<TData>(
    this ParallelModelResponse response,
    JsonSerializerOptions? options = null)
    where TData : class
```

The extension rejects a null response, creates or copies serializer options, inserts `FlexibleGuidJsonConverter` first, and deserializes the JSON element if it is neither undefined nor null. It preserves the original status, text and headers. Deserialization errors are not caught by this extension. Individual module clients may wrap them in SDK decode exceptions.

```csharp
using System.Text.Json;
using ParallelModel.Sdk;

// Example response model; replace with the contract of your endpoint.
ParallelModelResponse response = await client.GetAsync("api/v1/example");
ParallelModelResponse<ExampleResponse> typed =
    response.AsTyped<ExampleResponse>(new JsonSerializerOptions(JsonSerializerDefaults.Web));

public sealed class ExampleResponse
{
    public string? Name { get; set; }
}
```

## 12. Exception handling

The root rejects a null options object or HTTP method using `ArgumentNullException`. Options and unsafe endpoint checks can raise `ParallelModelConfigurationException`; request transport and response-body HTTP failures are wrapped in `ParallelModelTransportException`. Malformed JSON declared as JSON raises `ParallelModelResponseDecodeException`. An unreachable retry-loop terminal state raises `InvalidOperationException`.

For a final non-success response the root delegates to `ApiErrorFactory.FromResponseAsync` and disposes the response in a `finally` block. The earlier `Exceptions.zip` maps the statuses as follows:

| HTTP status | Exception |
|---|---|
| 401 | `ParallelModelAuthenticationException` |
| 403 | `ParallelModelAuthorizationException` |
| 400, 422 | `ParallelModelValidationException` |
| 404 | `ParallelModelNotFoundException` |
| 429 | `ParallelModelRateLimitException` |
| 500 and above | `ParallelModelServerException` |
| Other non-success statuses | `ParallelModelApiException` |

The earlier error factory reads the error body, truncates its string to 65,536 characters, attempts to extract error code, detail, validation errors, trace ID, request/correlation ID and Retry-After, and applies its redaction logic. Non-JSON raw error bodies are not echoed by that factory. Do not treat this as a guarantee that arbitrary diagnostic values or successful response bodies are free of sensitive data.

```csharp
using ParallelModel.Sdk.Exceptions;

try
{
    ParallelModelResponse response = await client.GetAsync("api/v1/example");
    Console.WriteLine(response.StatusCodeNumber);
}
catch (ParallelModelAuthenticationException)
{
    Console.Error.WriteLine("Authentication failed.");
    throw;
}
catch (ParallelModelApiException exception)
{
    Console.Error.WriteLine($"API request failed: HTTP {(int)exception.StatusCode}");
    throw;
}
catch (ParallelModelTransportException)
{
    Console.Error.WriteLine("HTTP transport failed.");
    throw;
}
catch (ParallelModelResponseDecodeException)
{
    Console.Error.WriteLine("API response could not be decoded.");
    throw;
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Request cancelled or timed out.");
    throw;
}
```

## 13. Internal transport reference

The following members are implementation details, not public SDK operations. Their declarations are included for SDK maintainers.

### `SendAuthApiAsync`

Sends an authenticated request with an optional JSON payload to the Auth API rather than the Core API.

```csharp
internal Task<ParallelModelResponse> SendAuthApiAsync(
    HttpMethod method,
    string endpoint,
    object? jsonPayload = null,
    IReadOnlyDictionary<string, string?>? query = null,
    TimeSpan? timeout = null,
    CancellationToken cancellationToken = default)
```

| Parameter | Description |
|---|---|
| `method` | The HTTP method to use for the request. |
| `endpoint` | The relative endpoint path within the target API. |
| `jsonPayload` | The optional request payload to serialize as JSON. |
| `query` | Optional query parameters to append to the request URI. |
| `timeout` | The optional request timeout; when omitted, the configured timeout is used. |
| `cancellationToken` | The cancellation token used to cancel the operation. |

**Returns:** A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.

### `SendApiContentAsync`

Sends a request with a linked timeout token, reads the response body, parses available JSON and collects response and content headers.

```csharp
private async Task<ParallelModelResponse> SendApiContentAsync(
    HttpMethod method,
    string endpoint,
    Func<HttpContent?>? contentFactory,
    IReadOnlyDictionary<string, string?>? query,
    IReadOnlyDictionary<string, string>? headers,
    TimeSpan? timeout,
    CancellationToken cancellationToken,
    Uri baseUri,
    string apiName)
```

| Parameter | Description |
|---|---|
| `method` | The HTTP method to use for the request. |
| `endpoint` | The relative endpoint path within the target API. |
| `contentFactory` | A factory that creates fresh HTTP content for each request attempt, or null when no content is required. |
| `query` | Optional query parameters to append to the request URI. |
| `headers` | Optional request headers. Authorization and X-ParallelModel-Region are managed by the client. |
| `timeout` | The optional request timeout; when omitted, the configured timeout is used. |
| `cancellationToken` | The cancellation token used to cancel the operation. |
| `baseUri` | The base URI of the target API. |
| `apiName` | The target API name used in diagnostics and error messages. |

**Returns:** A task that represents the asynchronous operation and returns the API response, including its status code, parsed JSON when available, raw text and headers.

### `CreateTimeoutToken`

Creates a linked cancellation token source that also cancels after the validated request timeout.

```csharp
internal CancellationTokenSource CreateTimeoutToken(
    TimeSpan? timeout,
    CancellationToken cancellationToken)
```

| Parameter | Description |
|---|---|
| `timeout` | The optional request timeout; when omitted, the configured timeout is used. |
| `cancellationToken` | The cancellation token used to cancel the operation. |

**Returns:** The linked cancellation token source, which the caller is responsible for disposing.

### `SendCoreAsync`

Sends an authenticated request to the Core API and returns the HTTP response without buffering its body.

```csharp
internal Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string endpoint,
    Func<HttpContent?>? contentFactory,
    IReadOnlyDictionary<string, string?>? query,
    IReadOnlyDictionary<string, string>? headers,
    CancellationToken cancellationToken)
```

| Parameter | Description |
|---|---|
| `method` | The HTTP method to use for the request. |
| `endpoint` | The relative endpoint path within the target API. |
| `contentFactory` | A factory that creates fresh HTTP content for each request attempt, or null when no content is required. |
| `query` | Optional query parameters to append to the request URI. |
| `headers` | Optional request headers. Authorization and X-ParallelModel-Region are managed by the client. |
| `cancellationToken` | The cancellation token used to cancel the operation. |

**Returns:** A task that returns the successful HTTP response message. The caller is responsible for disposing it.

### `SendApiAsync`

Builds and sends an authenticated HTTP request, applies the configured region and optionally refreshes the token and retries once after an unauthorized response.

```csharp
private async Task<HttpResponseMessage> SendApiAsync(
    HttpMethod method,
    string endpoint,
    Func<HttpContent?>? contentFactory,
    IReadOnlyDictionary<string, string?>? query,
    IReadOnlyDictionary<string, string>? headers,
    CancellationToken cancellationToken,
    Uri baseUri,
    string apiName)
```

| Parameter | Description |
|---|---|
| `method` | The HTTP method to use for the request. |
| `endpoint` | The relative endpoint path within the target API. |
| `contentFactory` | A factory that creates fresh HTTP content for each request attempt, or null when no content is required. |
| `query` | Optional query parameters to append to the request URI. |
| `headers` | Optional request headers. Authorization and X-ParallelModel-Region are managed by the client. |
| `cancellationToken` | The cancellation token used to cancel the operation. |
| `baseUri` | The base URI of the target API. |
| `apiName` | The target API name used in diagnostics and error messages. |

**Returns:** A task that returns the successful HTTP response message. The caller is responsible for disposing it.

### `BuildApiUri`

Constructs the API request URI from a safe relative endpoint and appends escaped query parameters while preserving any existing query string.

```csharp
private static Uri BuildApiUri(string endpoint, IReadOnlyDictionary<string, string?>? query, Uri baseUri, string apiName)
```

| Parameter | Description |
|---|---|
| `endpoint` | The relative endpoint path within the target API. |
| `query` | Optional query parameters to append to the request URI. |
| `baseUri` | The base URI of the target API. |
| `apiName` | The target API name used in diagnostics and error messages. |

**Returns:** The resulting absolute request URI.

### 13.1 Call graph

```text
GetAsync / PostAsync / PutAsync / DeleteAsync
  -> SendAsync
     -> SendContentAsync
        -> SendApiContentAsync (Core)
           -> CreateTimeoutToken
           -> SendApiAsync
              -> BuildApiUri
              -> GetTokenAsync
              -> HttpClient.SendAsync
              -> RefreshIfRejectedAsync (conditional)
              -> ApiErrorFactory.FromResponseAsync (non-success)
           -> ReadAsStringAsync / JSON parse / collect headers
           -> ParallelModelResponse

SendAuthApiAsync
  -> SendApiContentAsync (Auth)
     -> same buffered transport

SendCoreAsync
  -> SendApiAsync (Core)
     -> HttpResponseMessage (unbuffered; caller disposes)
```

## 14. Resource ownership and lifecycle

| Resource | Owner / lifetime |
|---|---|
| Internally created `HttpClient` | Root client; disposed by `Dispose()`. |
| Externally supplied `HttpClient` | Caller; root leaves it undisposed. |
| Specialized clients | Created by root and share it; no separate disposal invoked by root. |
| Per-attempt `HttpRequestMessage` | Transport; disposed on exiting its `using` scope. |
| Per-attempt `HttpContent` | Assigned to request, disposed with request. |
| Buffered response message | `SendApiContentAsync` disposes it. |
| Rejected or failed API response | `SendApiAsync` disposes it before retry or on error. |
| Successful raw `HttpResponseMessage` from `SendCoreAsync` | Internal caller must dispose. |
| Linked timeout token source | Buffered transport disposes it; direct caller of `CreateTimeoutToken` owns it. |

The root implements synchronous `IDisposable`, not `IAsyncDisposable`. It has no explicit disposed-state flag and does not explicitly dispose the authentication component. Reusing a client for multiple requests avoids recreating its HTTP client and authentication cache unnecessarily. Do not dispose it while operations that depend on it are in progress.

### External HTTP client example

```csharp
using HttpClient httpClient = new HttpClient();
using ParallelModelClient client = new ParallelModelClient(
    options, httpClient, TimeProvider.System);

await client.AuthenticateAsync();
// The external HttpClient is disposed by its owner, not by the SDK.
```

## 15. Integration and implementation considerations

These are observed constraints of the supplied snapshots, not code changes or claims that the server implements them differently.

- Use the correct configured base URI. The root's public request methods do not expose an Auth/Core selector.
- `GrantType` is not copied from caller options. The earlier default options constructor uses `client_credentials`.
- Authentication's earlier fixed scope string does not include ML scopes; actual authorization depends on the deployed server and granted credentials.
- API retries are limited to one retry after HTTP 401; authentication retries are governed separately by `MaxRetries`.
- Custom content factories must support replay by generating new content instances. Streaming downloads use specialized SDK operations rather than public buffered request methods.
- Root JSON serialization does not globally transform field names. Use the published DTOs and their serialization attributes.
- Response JSON decoding is based on actual body parsing, not solely Content-Type. Successful text responses are possible.
- The root does not implement polling, job-state semantics, artifact extraction, blob encryption or pipeline sequencing itself; those belong to specialized clients.
- Use HTTPS in production, avoid logging token and encryption-key values, and do not assume response text is redacted.

## 16. Verification and suggested integration tests

The source was statically inspected. Public and non-public signatures were extracted from the current file. Supporting authentication, model routing, response records and error mapping were checked against the prior uploads named in section 1.

| Test scenario | Expected behaviour from source | Execution status |
|---|---|---|
| Null constructor options | `ArgumentNullException` | Not run |
| Missing region or credentials | Configuration exception from supporting options class | Not run |
| Valid initialization | All exposed clients created | Not run |
| Core route with query parameters | Core base URI retained; query encoded | Not run |
| Model get-all | Auth base URI used by specialized model client | Not run |
| Caller attempts to override region or bearer token | Root transport uses configured region and acquired token | Not run |
| 401 followed by success | One refresh and second request if enabled | Not run |
| 401 followed by 401 | Authentication/API exception; no third attempt | Not run |
| 429 or 500 on Core request | API exception; no root transient retry | Not run |
| Cancellation during request | Cancellation propagates | Not run |
| Valid JSON | Cloned JSON element plus raw text | Not run |
| Non-JSON text | Null Data and original text | Not run |
| Malformed JSON with JSON media type | Decode exception | Not run |
| Empty response | Null Data | Not run |
| External HTTP client disposal | SDK does not dispose external client | Not run |

**Limitations:** no complete SDK build, actual API credentials, live requests, service-side controllers or runtime test results were used for this document. Example paths named `api/v1/example` are placeholders, not published endpoints. Earlier support files are not asserted to be the latest implementation. The current C# file has not been changed.
