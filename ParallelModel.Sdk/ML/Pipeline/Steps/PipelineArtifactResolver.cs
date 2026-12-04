using ParallelModel.Sdk.ML.Pipeline.Models;
using System.Text.Json;

namespace ParallelModel.Sdk.ML.Pipeline.Internal
{
    /// <summary>Resolves artifact paths, schema references and JSON response fields used by the pipeline.</summary>
    internal static class PipelineArtifactResolver
    {
        /// <summary>Extracts the filename from an artifact path.</summary>
        /// <param name="path">The file or artifact path.</param>
        /// <returns>The filename component of the path.</returns>
        internal static string FileName(string path) => path.Replace('\\', '/').Split('/').Last();

        /// <summary>Determines the lowercase file extension of an artifact path.</summary>
        /// <param name="path">The file or artifact path.</param>
        /// <returns>The lowercase extension without the leading period.</returns>
        internal static string Format(string path) => Path.GetExtension(FileName(path)).TrimStart('.').ToLowerInvariant();

        /// <summary>Checks whether the artifact path identifies the specified split.</summary>
        /// <param name="path">The file or artifact path.</param>
        /// <param name="role">The logical role assigned to an artifact.</param>
        /// <returns>True if the specified condition is met; otherwise, false.</returns>
        internal static bool IsSplit(string path, string role) => FileName(path).Equals(role + ".csv", StringComparison.OrdinalIgnoreCase)
            || FileName(path).Equals(role + ".tsv", StringComparison.OrdinalIgnoreCase);

        /// <summary>Checks whether the artifact filename matches the supplied name.</summary>
        /// <param name="path">The file or artifact path.</param>
        /// <param name="name">The name of the parameter being validated.</param>
        /// <returns>True if the specified condition is met; otherwise, false.</returns>
        internal static bool Named(string path, string name) => FileName(path).Equals(name, StringComparison.OrdinalIgnoreCase);

        /// <summary>Finds the required artifact by its logical role.</summary>
        /// <param name="artifacts">The extracted artifacts to search.</param>
        /// <param name="role">The logical role assigned to an artifact.</param>
        /// <returns>The resulting pipeline extracted artifact.</returns>
        internal static PipelineExtractedArtifact Required(IEnumerable<PipelineExtractedArtifact> artifacts, string role)
        {
            var matches = artifacts.Where(x => x.Role == role).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException($"Expected exactly one {role} artifact; found {matches.Length}.");
            return matches[0];
        }

        /// <summary>Creates an artifact reference using the supplied dataset schema.</summary>
        /// <param name="artifact">The extracted artifact or artifact reference.</param>
        /// <param name="schema">The dataset schema associated with the artifact.</param>
        /// <returns>The resulting pipeline artifact reference.</returns>
        internal static PipelineArtifactReference Reference(PipelineExtractedArtifact artifact, PipelineDatasetReference schema) =>
            new(artifact.BlobId, artifact.ArtifactPath, Format(artifact.ArtifactPath), schema.DataKind,
                schema.FeatureColumns, schema.TargetColumn, artifact.EncryptionKeyReference, artifact.SourceJobId, artifact.Partition);

        /// <summary>Creates a dataset reference from an artifact reference.</summary>
        /// <param name="artifact">The extracted artifact or artifact reference.</param>
        /// <returns>The resulting pipeline dataset reference.</returns>
        internal static PipelineDatasetReference Schema(PipelineArtifactReference artifact) =>
            new(artifact.BlobId, artifact.FileFormat, artifact.DataKind, artifact.FeatureColumns, artifact.TargetColumn, artifact.EncryptionKeyReference);

        /// <summary>Creates a JSON snapshot of a response payload.</summary>
        /// <param name="response">The response or event to process.</param>
        /// <returns>The resulting json element.</returns>
        internal static JsonElement Snapshot(object response) => response is JsonElement json ? json.Clone() :
            JsonSerializer.SerializeToElement(response, response.GetType());

        /// <summary>Attempts to find a JSON property using the supplied candidate names.</summary>
        /// <param name="obj">The JSON object to inspect.</param>
        /// <param name="value">The matching JSON value, when found.</param>
        /// <param name="names">The candidate property names to search for.</param>
        /// <returns>True if the specified condition is met; otherwise, false.</returns>
        internal static bool TryProperty(JsonElement obj, out JsonElement value, params string[] names)
        {
            if (obj.ValueKind == JsonValueKind.Object)
                foreach (var property in obj.EnumerateObject())
                    if (names.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
                    {
                        value = property.Value;
                        return true;
                    }
            value = default;
            return false;
        }

        /// <summary>Retrieves the operation payload from a JSON response.</summary>
        /// <param name="json">The JSON payload to parse.</param>
        /// <returns>The resulting json element.</returns>
        internal static JsonElement Payload(JsonElement json)
        {
            for (int depth = 0; depth < 4; depth++)
            {
                if (TryProperty(json, out var ok, "ok") && ok.ValueKind == JsonValueKind.False)
                    throw new InvalidOperationException("API response reported ok=false.");
                if (TryProperty(json, out var code, "status_code", "statusCode") && code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out int status) && status >= 400)
                    throw new InvalidOperationException($"API response reported status code {status}.");
                if (TryProperty(json, out var next, "response", "data") && next.ValueKind == JsonValueKind.Object)
                    json = next;
                else
                    return json;
            }
            return json;
        }

        /// <summary>Reads an identifier from the matching JSON property.</summary>
        /// <param name="json">The JSON payload to parse.</param>
        /// <param name="names">The candidate property names to search for.</param>
        /// <returns>The identifier read from the response.</returns>
        internal static Guid Id(JsonElement json, params string[] names)
        {
            var payload = Payload(json);
            if (TryProperty(payload, out var value, names) && value.ValueKind == JsonValueKind.String && value.TryGetGuid(out Guid id) && id != Guid.Empty)
                return id;
            throw new InvalidOperationException($"Missing valid {names[0]} in API response.");
        }

        /// <summary>Checks the reported outcome of an artifact extraction operation.</summary>
        /// <param name="json">The JSON payload to parse.</param>
        internal static void CheckExtract(JsonElement json)
        {
            var payload = Payload(json);
            if (TryProperty(payload, out var code, "upload_status_code", "uploadStatusCode") && code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out int statusCode) && statusCode >= 400)
                throw new InvalidOperationException($"Artifact upload failed with status code {statusCode}.");
            if (TryProperty(payload, out var status, "status") && status.ValueKind == JsonValueKind.String &&
                status.GetString()?.ToLowerInvariant() is "error" or "failed" or "cancelled" or "canceled")
                throw new InvalidOperationException("Artifact extraction reported failure.");
        }

        /// <summary>Reads the reported status from a JSON response.</summary>
        /// <param name="json">The JSON payload to parse.</param>
        /// <returns>The reported status.</returns>
        internal static string Status(JsonElement json)
        {
            var payload = Payload(json);
            if (!TryProperty(payload, out var value, "status") || value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
                throw new InvalidOperationException("Missing job status in API response.");
            return value.GetString()!.Trim().ToLowerInvariant();
        }

        /// <summary>Collects artifact paths from a JSON response.</summary>
        /// <param name="json">The JSON payload to parse.</param>
        /// <returns>The artifact paths found in the response.</returns>
        internal static IReadOnlyList<string> Paths(JsonElement json)
        {
            _ = Payload(json);
            var paths = new List<string>();
            Visit(json);
            return Array.AsReadOnly(paths.Distinct(StringComparer.Ordinal).ToArray());
            void Visit(JsonElement value)
            {
                if (value.ValueKind == JsonValueKind.Object)
                    foreach (var property in value.EnumerateObject())
                    {
                        if (property.Name.Equals("artifact_files", StringComparison.OrdinalIgnoreCase) || property.Name.Equals("artifactFiles", StringComparison.OrdinalIgnoreCase))
                        {
                            if (property.Value.ValueKind != JsonValueKind.Array)
                                throw new InvalidOperationException("artifact_files must be an array.");
                            foreach (var item in property.Value.EnumerateArray())
                            {
                                if (item.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString()))
                                    throw new InvalidOperationException("Invalid artifact path.");
                                paths.Add(item.GetString()!);
                            }
                        }
                        else
                            Visit(property.Value);
                    }
                else if (value.ValueKind == JsonValueKind.Array)
                    foreach (var item in value.EnumerateArray())
                        Visit(item);
            }
        }
    }
}