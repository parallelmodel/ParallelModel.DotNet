using ParallelModel.Sdk.UnitTests.Cache;
using ParallelModel.Sdk.UnitTests.Models;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers
{
    internal static class MLDatasetHelper
    {
        private static bool IsCompatible(DatasetProfile datasetProfile, string algorithm)
        {
            // The current request contract has no separate target blob or text pipeline.
            if (datasetProfile.FeatureType == DatasetFeatureType.SparseNumerical)
                return false;
            if (algorithm is "ParameterGrid" or "ParameterSampler")
                return true;
            if (algorithm is "LeaveOneOut" or "LeavePOut")
                return datasetProfile.AllowLeaveOneOut && datasetProfile.FeatureType == DatasetFeatureType.Numerical;
            if (datasetProfile.TaskType is DatasetTaskType.MultiOutputRegression or DatasetTaskType.MultilabelClassification)
                return false; // Current contract only exposes one target column.
                              // Row splitting does not require fitting a numeric estimator.
            if (algorithm is "KFold" or "RepeatedKFold" or "ShuffleSplit" or "TrainTestSplit" or "TimeSeriesSplit")
                return true;
            if (algorithm is "StratifiedKFold" or "StratifiedShuffleSplit" or "RepeatedStratifiedKFold")
                return datasetProfile.IsClassification;
            if (algorithm == "CheckCv")
                return datasetProfile.IsClassification || datasetProfile.IsRegression;
            if (datasetProfile.FeatureType != DatasetFeatureType.Numerical)
                return false;
            if (algorithm is "FixedThresholdClassifier" or "TunedThresholdClassifierCV")
                return datasetProfile.TaskType == DatasetTaskType.BinaryClassification;
            // Current typed search/curve contracts expose C, not Ridge's alpha.
            if (algorithm is "GridSearchCV" or "RandomizedSearchCV" or "HalvingGridSearchCV" or
                "HalvingRandomSearchCV" or "ValidationCurve" or "ValidationCurveDisplay")
                return datasetProfile.IsClassification;
            return datasetProfile.IsClassification || datasetProfile.IsRegression;
        }

        internal static bool IsCompatible(string datasetName, string algorithm) =>
            IsCompatible(ResolveDatasetProfile(datasetName), algorithm);

        // Profiles describe the dataset requests currently used by ML.Dataset.cs.
        // Revisit these when the cached dataset generation parameters change.
        internal static DatasetProfile ResolveDatasetProfile(string datasetName) => datasetName switch
        {
            "Fetch20Newsgroups" => new(DatasetTaskType.MulticlassClassification, DatasetFeatureType.Text),
            "Fetch20NewsgroupsVectorized" => new(DatasetTaskType.MulticlassClassification, DatasetFeatureType.SparseNumerical),
            "FetchOpenml" => new(DatasetTaskType.MulticlassClassification, AllowLeaveOneOut: true), // data_id=61 (Iris)
            "LoadIris" or "LoadWine" => new(DatasetTaskType.MulticlassClassification, AllowLeaveOneOut: true),
            "LoadBreastCancer" or "MakeCircles" or "MakeMoons" or "MakeHastie102" => new(DatasetTaskType.BinaryClassification),
            "MakeBlobs" or "MakeClassification" or "MakeGaussianQuantiles" => new(DatasetTaskType.MulticlassClassification),
            "FetchCaliforniaHousing" or "LoadDiabetes" or "MakeRegression" or "MakeFriedman1" or
            "MakeFriedman2" or "MakeFriedman3" or "MakeSparseUncorrelated" => new(DatasetTaskType.Regression),
            "LoadLinnerud" => new(DatasetTaskType.MultiOutputRegression),
            "MakeMultilabelClassification" => new(DatasetTaskType.MultilabelClassification),
            "MakeBiclusters" or "MakeCheckerboard" or "MakeLowRankMatrix" or "MakeSCurve" or
            "MakeSparseCodedSignal" or "MakeSparseSpdMatrix" or "MakeSpdMatrix" or "MakeSwissRoll" => new(DatasetTaskType.Unsupervised),
            _ => throw new ArgumentOutOfRangeException(nameof(datasetName), datasetName, "No dataset profile defined.")
        };

        internal static async Task<DatasetFixture> LoadDatasetAsync(string datasetName, Guid modelId,
            string cacheDirectory, CancellationToken cancellationToken)
        {
            List<DatasetCacheEntry> entries = await SharedCacheHelper.ReadAsync<List<DatasetCacheEntry>>(
                cacheDirectory, DatasetCacheEntry.FileName, cancellationToken)
                ?? throw new FileNotFoundException("Run the dataset tests first.",
                    Path.Combine(cacheDirectory, DatasetCacheEntry.FileName));
            DatasetCacheEntry datasetEntry = entries.SingleOrDefault(entry =>
                entry.ModelId == modelId && entry.Dataset == datasetName)
                ?? throw new InvalidOperationException($"No cached dataset '{datasetName}' for model {modelId}.");

            // Preserve the original artifact preference; do not guess from other files.
            DatasetArtifactCacheEntry datasetArtifact = new[] { "dataset.csv", "dataset.tsv", "dataset.npz" }
                .Select(artifactPath => datasetEntry.Artifacts.SingleOrDefault(artifact =>
                    string.Equals(artifact.ArtifactPath, artifactPath, StringComparison.OrdinalIgnoreCase)))
                .FirstOrDefault(artifact => artifact is not null)
                ?? throw new InvalidOperationException($"No dataset.csv, dataset.tsv or dataset.npz entry for '{datasetName}'.");

            // Dataset.Run saves the result under the run ID stored in its cache.
            string datasetOutputDirectory = Path.Combine(SharedEnvironmentHelper.OutputDirectory,
                "datasets", datasetEntry.Dataset, datasetEntry.RunId);
            string? resultPath = Directory.Exists(datasetOutputDirectory)
                ? Directory.EnumerateFiles(datasetOutputDirectory, "*-result.json").SingleOrDefault()
                : null;
            List<string> featureColumns = new();
            string? targetColumn = null;
            if (resultPath is not null)
            {
                using JsonDocument jsonDocument = JsonDocument.Parse(
                    await File.ReadAllTextAsync(resultPath, cancellationToken));
                JsonElement root = jsonDocument.RootElement;
                if (root.TryGetProperty("response", out JsonElement response))
                    root = response;
                if (root.TryGetProperty("stats", out JsonElement stats) || root.TryGetProperty("Stats", out stats))
                {
                    if (stats.ValueKind == JsonValueKind.Object)
                    {
                        featureColumns = ReadColumns(stats, "feature_columns", "FeatureColumns");
                        List<string> targetColumns = ReadColumns(stats, "target_columns", "TargetColumns");
                        if (targetColumns.Count == 1)
                            targetColumn = targetColumns[0];
                        featureColumns = featureColumns.Where(featureColumn =>
                            !targetColumns.Contains(featureColumn, StringComparer.Ordinal)).ToList();
                    }
                }
            }
            if (targetColumn is null)
                Console.WriteLine($"Dataset '{datasetName}': no single target column in local result metadata; passing no explicit target.");
            return new DatasetFixture(datasetArtifact.BlobId,
                Path.GetExtension(datasetArtifact.ArtifactPath).TrimStart('.').ToLowerInvariant(),
                featureColumns, targetColumn, datasetArtifact.ArtifactPath, ResolveDatasetProfile(datasetName));
        }

        private static List<string> ReadColumns(JsonElement stats, string snakeCaseName, string pascalCaseName)
        {
            if ((stats.TryGetProperty(snakeCaseName, out JsonElement columns) || stats.TryGetProperty(pascalCaseName, out columns)) &&
                columns.ValueKind == JsonValueKind.Array)
                return columns.EnumerateArray().Where(column => column.ValueKind == JsonValueKind.String)
                    .Select(column => column.GetString()!).ToList();
            return new List<string>();
        }
    }
}