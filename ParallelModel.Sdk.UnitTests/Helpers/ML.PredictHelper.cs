using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers;

internal static class MLPredictHelper
{
    internal sealed record ModelArtifact(Guid BlobId, string ArtifactPath, Guid JobId,
        Guid TrainBlobId, Guid TestBlobId, string RunId);

    internal static async Task<ModelArtifact> ResolveModelAsync(string module, string dataset,
        string modelselection, string impute, string preprocessing, string algorithm,
        CancellationToken cancellationToken)
    {
        // The module caches share the same artifact schema, with module-specific algorithm keys.
        (string fileName, string algorithmProperty) = module.ToLowerInvariant() switch
        {
            "tree" => ("ml.tree.json", "treealgo"),
            "svm" => ("ml.svm.json", "svmalgo"),
            "linearmodel" => ("ml.linearmodel.json", "linearmodelalgo"),
            "isotonic" => ("ml.isotonic.json", "isotonicalgo"),
            "kernelridge" => ("ml.kernelridge.json", "kernelRidgealgo"),
            "naivebayes" => ("ml.naivebayes.json", "naiveBayesalgo"),
            "neighbors" => ("ml.neighbors.json", "neighborsalgo"),
            "neuralnetwork" => ("ml.neuralnetwork.json", "neuralNetworkalgo"),
            "ensemble" => ("ml.ensemble.json", "ensemblealgo"),
            _ => throw new NotSupportedException($"Predict cache resolution for '{module}' has not been enabled.")
        };
        List<JsonElement> entries = await SharedCacheHelper.ReadAsync<List<JsonElement>>(
            SharedEnvironmentHelper.CacheDirectory, fileName, cancellationToken)
            ?? throw new FileNotFoundException($"Run {module} training first ({fileName} is missing).");

        ModelArtifact[] matches = entries.Where(entry =>
                Matches(entry, "dataset", dataset) &&
                Matches(entry, "modelselection", modelselection) &&
                Matches(entry, "impute", impute) &&
                Matches(entry, "preprocessing", preprocessing) &&
                Matches(entry, algorithmProperty, algorithm) &&
                Matches(entry, "partition", "test") &&
                Matches(entry, "artifactPath", "model/model.joblib"))
            .Select(entry => new ModelArtifact(
                entry.GetProperty("blobId").GetGuid(),
                entry.GetProperty("artifactPath").GetString()!,
                entry.GetProperty("jobId").GetGuid(),
                entry.GetProperty("trainBlobId").GetGuid(),
                entry.GetProperty("testBlobId").GetGuid(),
                entry.GetProperty("runId").GetString()!))
            .DistinctBy(entry => (entry.BlobId, entry.JobId, entry.RunId)).ToArray();
        if (matches.Length != 1)
            throw new InvalidOperationException($"Expected one cached {module} model for {dataset}/{modelselection}/{impute}/{preprocessing}/{algorithm}; found {matches.Length}.");
        ModelArtifact match = matches[0];
        if (match.BlobId == Guid.Empty || match.JobId == Guid.Empty || string.IsNullOrWhiteSpace(match.RunId))
            throw new InvalidOperationException($"The {module} cache entry is missing its model blob, job or run ID.");
        return match;
    }

    private static bool Matches(JsonElement entry, string propertyName, string expected) =>
        entry.TryGetProperty(propertyName, out JsonElement value) &&
        value.ValueKind == JsonValueKind.String &&
        string.Equals(value.GetString(), expected, StringComparison.OrdinalIgnoreCase);

    internal static string ResolveRunDirectory(string module, string dataset, string modelselection,
        string impute, string preprocessing, string algorithm, ModelArtifact model)
    {
        string moduleDirectory = Path.Combine(SharedEnvironmentHelper.OutputDirectory, module);
        string runDirectory = Path.Combine(moduleDirectory,
            $"{dataset}-{modelselection}-{impute}-{preprocessing}", algorithm, model.RunId);
        if (Directory.Exists(runDirectory))
            return runDirectory;
        if (!Directory.Exists(moduleDirectory))
            throw new DirectoryNotFoundException(moduleDirectory);
        string[] matches = Directory.GetDirectories(moduleDirectory, model.RunId, SearchOption.AllDirectories);
        if (matches.Length != 1)
            throw new DirectoryNotFoundException($"Cannot uniquely locate {module} run {model.RunId}.");
        return matches[0];
    }

    internal static List<string> ReadFeatures(string runDirectory, ModelArtifact model)
    {
        string requestPath = Directory.GetFiles(runDirectory, "*-request.json", SearchOption.TopDirectoryOnly).Single();
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(requestPath));
        JsonElement input = document.RootElement.GetProperty("input");
        if (input.GetProperty("train_blob_id").GetGuid() != model.TrainBlobId ||
            input.GetProperty("test_blob_id").GetGuid() != model.TestBlobId)
            throw new InvalidOperationException("Saved training request does not match the cached model inputs.");
        return input.GetProperty("feature_columns").EnumerateArray()
            .Select(feature => feature.GetString() ?? throw new FormatException("Missing feature name.")).ToList();
    }
}
