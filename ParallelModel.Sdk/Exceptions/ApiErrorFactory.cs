using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ParallelModel.Sdk.Exceptions
{
    /// <summary>
    /// Creates SDK API exceptions from OAuth errors and HTTP responses, with redaction of sensitive response data.
    /// </summary>
    internal static class ApiErrorFactory
    {
        /// <summary>
        /// Contains the sensitive name fragments used to identify fields requiring redaction.
        /// </summary>
        private static readonly string[] SensitiveNames =
        [
            "password", "secret", "token", "authorization", "credential", "apikey",
        "encryptionkey", "privatekey", "cookie", "clientassertion", "connectionstring",
        "sas", "signature"
        ];

        /// <summary>
        /// Determines whether a key contains a recognized sensitive name after normalization.
        /// </summary>
        /// <param name="key">The key to inspect.</param>
        /// <returns>True if the normalized key contains a recognized sensitive name; otherwise, false.</returns>
        internal static bool IsSensitive(string key)
        {
            var normalized = new string(key.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
            return SensitiveNames.Any(normalized.Contains);
        }

        /// <summary>
        /// Redacts recognized authorization credentials, sensitive values and URL query strings from text.
        /// </summary>
        /// <param name="value">The text to sanitize.</param>
        /// <returns>The sanitized text, truncated to at most 8,000 characters.</returns>
        internal static string Redact(string value)
        {
            string sanitized = Regex.Replace(value, @"(?i)\b(?:Bearer|Basic)\s+[A-Za-z0-9._~+/=-]+", "[REDACTED AUTHORIZATION]");
            sanitized = Regex.Replace(sanitized,
                @"(?i)([""']?(?:client[_-]?secret|access[_-]?token|refresh[_-]?token|id[_-]?token|api[_-]?key|input[_-]?encryption[_-]?key|output[_-]?encryption[_-]?key|x[_-]?parallelmodel[_-]?encryption[_-]?key|encryption[_-]?key|password|authorization)[""']?\s*[:=]\s*)(?:[""'][^""']*[""']|[^\s,;\]}]+)",
                "$1[REDACTED]");
            sanitized = Regex.Replace(sanitized, @"(?i)(https?://[^\s?#,)]+)\?[^\s,)]+", "$1?[REDACTED]");
            return sanitized.Length <= 8_000 ? sanitized : sanitized[..8_000];
        }

        /// <summary>
        /// Attempts to locate a JSON object property using a case-insensitive name comparison.
        /// </summary>
        /// <param name="root">The JSON element to inspect.</param>
        /// <param name="key">The property name to locate.</param>
        /// <param name="found">When this method returns, the matching property value or the default JSON element.</param>
        /// <returns>True if a matching property exists; otherwise, false.</returns>
        private static bool TryProperty(JsonElement root, string key, out JsonElement found)
        {
            if (root.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in root.EnumerateObject())
                {
                    if (string.Equals(property.Name, key, StringComparison.OrdinalIgnoreCase))
                    {
                        found = property.Value;
                        return true;
                    }
                }
            }
            found = default;
            return false;
        }

        /// <summary>
        /// Returns the sanitized text representation of the first matching non-null JSON property.
        /// </summary>
        /// <param name="root">The JSON element to inspect.</param>
        /// <param name="keys">The candidate property names in search order.</param>
        /// <returns>The sanitized property value, or null if no non-null property matches.</returns>
        internal static string? TextProperty(JsonElement root, params string[] keys)
        {
            foreach (string key in keys)
            {
                if (!TryProperty(root, key, out var value) || value.ValueKind == JsonValueKind.Null)
                    continue;
                return Redact(value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : value.ToString());
            }
            return null;
        }

        /// <summary>
        /// Creates an authentication exception for an OAuth error reported in a successful HTTP response.
        /// </summary>
        /// <param name="code">The OAuth error code to sanitize.</param>
        /// <param name="detail">The optional OAuth error detail to sanitize.</param>
        /// <returns>An authentication exception with HTTP status OK and sanitized error information.</returns>
        internal static ParallelModelApiException OAuthError(string code, string? detail)
            => new ParallelModelAuthenticationException("OAuth server returned an error.", HttpStatusCode.OK,
                Redact(code), detail is null ? null : Redact(detail), null, null,
                new Dictionary<string, string[]>(), null);

        /// <summary>
        /// Asynchronously creates an API exception appropriate for the HTTP response status.
        /// </summary>
        /// <param name="response">The HTTP response containing error information.</param>
        /// <param name="message">The contextual error message to include in the exception.</param>
        /// <param name="cancellationToken">A token used to cancel reading the response content.</param>
        /// <returns>A task whose result is the API exception containing available sanitized error details, validation errors and diagnostic headers.</returns>
        /// <exception cref="OperationCanceledException">Reading the response content is cancelled.</exception>
        /// <remarks>
        /// The response body is limited to 65,536 characters for parsing. Non-JSON response text is not included in the exception.
        /// </remarks>
        internal static async Task<ParallelModelApiException> FromResponseAsync(
            HttpResponseMessage response, string message, CancellationToken cancellationToken)
        {
            string raw;
            try
            {
                raw = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                if (raw.Length > 65_536)
                    raw = raw[..65_536];
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                raw = "";
            }

            string? code = null;
            string? detail = null;
            string? trace = null;
            string? requestId = null;
            Dictionary<string, string[]> errors = new(StringComparer.OrdinalIgnoreCase);
            try
            {
                using JsonDocument doc = JsonDocument.Parse(raw);
                var root = doc.RootElement;
                JsonElement inner = default;
                if (TryProperty(root, "error", out var errorValue))
                {
                    if (errorValue.ValueKind == JsonValueKind.Object)
                        inner = errorValue;
                    else if (errorValue.ValueKind == JsonValueKind.String)
                        code = Redact(errorValue.GetString() ?? "");
                }
                code ??= TextProperty(root, "error_code", "errorCode", "code");
                code ??= TextProperty(inner, "error_code", "errorCode", "code");
                detail = TextProperty(root, "detail", "error_description", "errorDescription", "message", "title");
                detail ??= TextProperty(inner, "detail", "error_description", "errorDescription", "message", "title");
                trace = TextProperty(root, "traceId", "trace_id");
                trace ??= TextProperty(inner, "traceId", "trace_id");
                requestId = TextProperty(root, "requestId", "request_id", "correlationId", "correlation_id");
                requestId ??= TextProperty(inner, "requestId", "request_id", "correlationId", "correlation_id");

                if (!TryProperty(root, "errors", out var validation))
                    TryProperty(inner, "errors", out validation);
                if (validation.ValueKind == JsonValueKind.Object)
                {
                    foreach (var property in validation.EnumerateObject())
                    {
                        if (IsSensitive(property.Name))
                        {
                            errors[property.Name] = ["[REDACTED]"];
                            continue;
                        }
                        if (property.Value.ValueKind == JsonValueKind.Array)
                            errors[property.Name] = property.Value.EnumerateArray().Select(item => Redact(item.ToString())).ToArray();
                        else
                            errors[property.Name] = [Redact(property.Value.ToString())];
                    }
                }
            }
            catch (JsonException) { /* Body is not JSON; do not echo potentially sensitive raw text. */ }

            string? retryAfter = response.Headers.TryGetValues("Retry-After", out var retryValues)
                ? Redact(string.Join(",", retryValues)) : null;
            if (response.Headers.TryGetValues("traceparent", out var traceValues) && trace is null)
                trace = Redact(traceValues.FirstOrDefault() ?? "");
            foreach (var key in new[] { "x-request-id", "x-ms-request-id", "x-correlation-id", "request-id" })
            {
                if (requestId is null && response.Headers.TryGetValues(key, out var values))
                    requestId = Redact(values.FirstOrDefault() ?? "");
            }

            var status = response.StatusCode;
            string safeMessage = $"{message} (HTTP {(int)status}).";
            return status switch
            {
                HttpStatusCode.Unauthorized => new ParallelModelAuthenticationException(safeMessage, status, code, detail, trace, requestId, errors, retryAfter),
                HttpStatusCode.Forbidden => new ParallelModelAuthorizationException(safeMessage, status, code, detail, trace, requestId, errors, retryAfter),
                HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity => new ParallelModelValidationException(safeMessage, status, code, detail, trace, requestId, errors, retryAfter),
                HttpStatusCode.NotFound => new ParallelModelNotFoundException(safeMessage, status, code, detail, trace, requestId, errors, retryAfter),
                HttpStatusCode.TooManyRequests => new ParallelModelRateLimitException(safeMessage, status, code, detail, trace, requestId, errors, retryAfter),
                _ when (int)status >= 500 => new ParallelModelServerException(safeMessage, status, code, detail, trace, requestId, errors, retryAfter),
                _ => new ParallelModelApiException(safeMessage, status, code, detail, trace, requestId, errors, retryAfter)
            };
        }
    }
}