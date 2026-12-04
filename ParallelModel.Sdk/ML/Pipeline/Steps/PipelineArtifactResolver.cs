using ParallelModel.Sdk.ML.Pipeline.Models;
using System.Text.Json;

namespace ParallelModel.Sdk.ML.Pipeline.Internal
{
    internal static class PipelineArtifactResolver
    {
        internal static string FileName(string path) => path.Replace('\\', '/').Split('/').Last();

        internal static string Format(string path) => Path.GetExtension(FileName(path)).TrimStart('.').ToLowerInvariant();

        internal static bool IsSplit(string path, string role) => FileName(path).Equals(role + ".csv", StringComparison.OrdinalIgnoreCase)
            || FileName(path).Equals(role + ".tsv", StringComparison.OrdinalIgnoreCase);

        internal static bool Named(string path, string name) => FileName(path).Equals(name, StringComparison.OrdinalIgnoreCase);

        internal static PipelineExtractedArtifact Required(IEnumerable<PipelineExtractedArtifact> artifacts, string role)
        {
            var matches = artifacts.Where(x => x.Role == role).ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException($"Expected exactly one {role} artifact; found {matches.Length}.");
            return matches[0];
        }

        internal static PipelineArtifactReference Reference(PipelineExtractedArtifact artifact, PipelineDatasetReference schema) =>
            new(artifact.BlobId, artifact.ArtifactPath, Format(artifact.ArtifactPath), schema.DataKind,
                schema.FeatureColumns, schema.TargetColumn, artifact.EncryptionKeyReference, artifact.SourceJobId, artifact.Partition);

        internal static PipelineDatasetReference Schema(PipelineArtifactReference artifact) =>
            new(artifact.BlobId, artifact.FileFormat, artifact.DataKind, artifact.FeatureColumns, artifact.TargetColumn, artifact.EncryptionKeyReference);

        internal static JsonElement Snapshot(object response) => response is JsonElement json ? json.Clone() :
            JsonSerializer.SerializeToElement(response, response.GetType());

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

        internal static Guid Id(JsonElement json, params string[] names)
        {
            var payload = Payload(json);
            if (TryProperty(payload, out var value, names) && value.ValueKind == JsonValueKind.String && value.TryGetGuid(out Guid id) && id != Guid.Empty)
                return id;
            throw new InvalidOperationException($"Missing valid {names[0]} in API response.");
        }

        internal static void CheckExtract(JsonElement json)
        {
            var payload = Payload(json);
            if (TryProperty(payload, out var code, "upload_status_code", "uploadStatusCode") && code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out int statusCode) && statusCode >= 400)
                throw new InvalidOperationException($"Artifact upload failed with status code {statusCode}.");
            if (TryProperty(payload, out var status, "status") && status.ValueKind == JsonValueKind.String &&
                status.GetString()?.ToLowerInvariant() is "error" or "failed" or "cancelled" or "canceled")
                throw new InvalidOperationException("Artifact extraction reported failure.");
        }

        internal static string Status(JsonElement json)
        {
            var payload = Payload(json);
            if (!TryProperty(payload, out var value, "status") || value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString()))
                throw new InvalidOperationException("Missing job status in API response.");
            return value.GetString()!.Trim().ToLowerInvariant();
        }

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