using ParallelModel.Sdk.Blob;
using ParallelModel.Sdk.Blob.Models;
using System.Text.Json;
using static ParallelModel.Sdk.UnitTests.Helpers.TestCacheHelper;
using static ParallelModel.Sdk.UnitTests.Helpers.TestCsvValidationHelper;
using static ParallelModel.Sdk.UnitTests.Helpers.TestJobHelper;
using static ParallelModel.Sdk.UnitTests.Helpers.TestResponseWriterHelper;

namespace ParallelModel.Sdk.UnitTests.Helpers
{
    internal static class TestTrainingInputHelper
    {
        internal sealed record TargetSource(Guid BlobId, string Stage, CsvTable Table);
        internal static async Task<(CsvTable Table, Guid TargetSourceBlobId)> RestoreTargetAsync(
            CsvTable selectedTable, FeatureSelectionCacheEntry featureSelectionCacheEntry, Guid? imputedBlobId,
            string cacheDirectory, ParallelModelBlobClient parallelModelBlobClient, Guid modelId, string encryptionKey,
            Func<string, object, Task> saveAsync, CancellationToken cancellationToken)
        {
            List<TargetSource> targetSources = [new(featureSelectionCacheEntry.BlobId, "feature-selection", selectedTable)];
            async Task AddSourceAsync(Guid blobId, string stage)
            {
                if (blobId == Guid.Empty || targetSources.Any(source => source.BlobId == blobId))
                    throw new FormatException($"Invalid or repeated {stage} blob ID: {blobId}.");
                byte[] bytes = await RetryAsync(() => parallelModelBlobClient.DownloadBytesAsync(modelId, blobId, encryptionKey), cancellationToken);
                CsvTable csvTable = ParseCsv(bytes);
                targetSources.Add(new TargetSource(blobId, stage, csvTable));
                await saveAsync($"{featureSelectionCacheEntry.Partition}-target-source-{stage}", new
                {
                    blobId,
                    stage,
                    columns = csvTable.Headers,
                    rows = csvTable.Rows.Count,
                    targetColumn = FindTarget(csvTable)
                });
            }
            if (FindTarget(targetSources[^1].Table) is null)
                await AddSourceAsync(featureSelectionCacheEntry.InputBlobId, "preprocessing");
            if (FindTarget(targetSources[^1].Table) is null && imputedBlobId.HasValue)
                await AddSourceAsync(imputedBlobId.Value, "impute");
            if (FindTarget(targetSources[^1].Table) is null && imputedBlobId.HasValue)
            {
                Guid? splitBlobId = await FindParentBlobIdAsync(cacheDirectory, "ml.impute.json",
                    featureSelectionCacheEntry, imputedBlobId.Value, cancellationToken);
                if (splitBlobId.HasValue)
                    await AddSourceAsync(splitBlobId.Value, "model-selection");
            }
            TargetSource targetSource = targetSources[^1];
            string sourceTarget = FindTarget(targetSource.Table) ?? throw new FormatException(
                $"No original target/label found for {featureSelectionCacheEntry.Dataset}/{featureSelectionCacheEntry.Partition}. " +
                $"Checked {string.Join(", ", targetSources.Select(source => $"{source.Stage}:{source.BlobId}"))}. " +
                "Ensure ml.preprocessing.json and ml.impute.json contain the exact inputBlobId lineage and the original split CSV preserves its target.");
            CsvTable labelledTable = NormalizeTarget(targetSource.Table, sourceTarget);
            ValidatePartition(labelledTable, featureSelectionCacheEntry.Partition);
            for (int index = targetSources.Count - 2; index >= 0; index--)
            {
                TargetSource childSource = targetSources[index];
                TargetSource parentSource = targetSources[index + 1];
                ValidatePartition(childSource.Table, featureSelectionCacheEntry.Partition);
                // Feature selection is a projection, so its retained feature values must
                // match the preprocessing artifact. Scalers/imputers can change values.
                bool isProjection = childSource.Stage == "feature-selection";
                (CsvTable restoredTable, string matchMethod) = AttachTarget(childSource.Table, labelledTable, isProjection);
                labelledTable = restoredTable;
                await saveAsync($"{featureSelectionCacheEntry.Partition}-target-join-{childSource.Stage}", new
                {
                    childBlobId = childSource.BlobId,
                    parentBlobId = parentSource.BlobId,
                    matchMethod,
                    rows = labelledTable.Rows.Count
                });
            }
            return (labelledTable, targetSource.BlobId);
        }

        internal static async Task<Guid> UploadPreparedCsvAsync(ParallelModelBlobClient parallelModelBlobClient, Guid modelId,
            string encryptionKey, string algorithmDirectory, string partition, string category, string algorithm, bool withoutTarget, CsvTable csvTable,
            Func<string, object, Task> saveAsync, CancellationToken cancellationToken)
        {
            string fileName = withoutTarget ? $"{partition}-features.csv" : $"{partition}-with-target.csv";
            string artifactPath = await SaveArtifactAsync(algorithmDirectory,
                $"inputs/{fileName}", EncodeCsv(csvTable), cancellationToken);
            await WaitToSendAsync(cancellationToken);
            ParallelModelResponse parallelModelResponse = await parallelModelBlobClient.UploadAsync(modelId, artifactPath, encryptionKey,
                name: fileName, description: withoutTarget ? "Prepared unlabelled features" : "Training-selected features with original target",
                recordType: "Generic", accessTier: "Hot",
                tags: [category, algorithm, partition], timeout: ApiTimeout, cancellationToken: cancellationToken);
            ParallelModelResponse<ParallelModelBlobResponseModel> parallelModelBlobResponseModel = parallelModelResponse.AsTyped<ParallelModelBlobResponseModel>();
            await saveAsync($"{partition}-{(withoutTarget ? "features" : "with-target")}-upload-response", parallelModelBlobResponseModel);
            Assert.True(parallelModelBlobResponseModel.Ok);
            Guid blobId = parallelModelBlobResponseModel.Data?.Id ?? throw new JsonException("Prepared input upload returned no blob ID.");
            Assert.NotEqual(Guid.Empty, blobId);
            return blobId;
        }

        internal sealed record PreparedInput(Guid TrainBlobId, Guid TestBlobId, string[] FeatureColumns, string? TargetColumn);
        internal static async Task<PreparedInput> PrepareAsync(ParallelModelClient parallelModelClient, Guid modelId,
            string encryptionKey, string cacheDirectory, FeatureSelectionCacheEntry trainCacheEntry, FeatureSelectionCacheEntry testCacheEntry,
            Guid? trainImputedBlobId, Guid? testImputedBlobId, string algorithmDirectory, string category, string algorithm,
            bool withoutTarget, bool isRegression, Func<string, object, Task> SaveAsync, CancellationToken cancellationToken)
        {
            ParallelModelBlobClient parallelModelBlobClient = new(parallelModelClient);
            byte[] trainBytes = await RetryAsync(() => parallelModelBlobClient.DownloadBytesAsync(modelId, trainCacheEntry.BlobId, encryptionKey), cancellationToken);
            byte[] testBytes = await RetryAsync(() => parallelModelBlobClient.DownloadBytesAsync(modelId, testCacheEntry.BlobId, encryptionKey), cancellationToken);
            CsvTable trainTable = ParseCsv(trainBytes);
            CsvTable testTable = ParseCsv(testBytes);
            string? trainTarget = FindTarget(trainTable);
            string? testTarget = FindTarget(testTable);
            string[] featureColumns = GetFeatures(trainTable, trainTarget);
            string[] testFeatureColumns = GetFeatures(testTable, testTarget);
            if (featureColumns.Length == 0)
                throw new FormatException("Training selected_dataset.csv has no feature columns.");
            ValidatePartition(trainTable, "train");
            ValidatePartition(testTable, "test");
            ValidateNumericFeatures(trainTable, featureColumns);
            Guid trainBlobId = trainCacheEntry.BlobId;
            Guid testBlobId = testCacheEntry.BlobId;
            bool trainNeedsUpload = withoutTarget && trainTarget is not null;
            bool testNeedsUpload = withoutTarget && testTarget is not null;

            // Recover targets before aligning the feature schema, so that the original
            // selected artifacts remain available for verifying their upstream lineage.
            if (!withoutTarget && (trainTarget is null || testTarget is null || trainTarget != testTarget))
            {
                (CsvTable restoredTrainTable, Guid trainTargetSourceBlobId) = await RestoreTargetAsync(
                    trainTable, trainCacheEntry, trainImputedBlobId, cacheDirectory,
                    parallelModelBlobClient, modelId, encryptionKey, SaveAsync, cancellationToken);
                (CsvTable restoredTestTable, Guid testTargetSourceBlobId) = await RestoreTargetAsync(
                    testTable, testCacheEntry, testImputedBlobId, cacheDirectory,
                    parallelModelBlobClient, modelId, encryptionKey, SaveAsync, cancellationToken);
                trainTable = restoredTrainTable;
                testTable = restoredTestTable;
                trainTarget = "target";
                testTarget = "target";
                trainNeedsUpload = true;
                testNeedsUpload = true;
                await SaveAsync("restored-target-sources", new
                {
                    trainTargetSourceBlobId,
                    testTargetSourceBlobId,
                    targetColumn = trainTarget
                });
            }

            // The training selection is authoritative. Never fit a selector on test,
            // take the intersection, or invent missing values. Recover the test columns
            // from the exact preprocessing blob recorded in the feature-selection cache.
            if (!featureColumns.SequenceEqual(testFeatureColumns, StringComparer.Ordinal))
            {
                string[] missingColumns = featureColumns.Except(testFeatureColumns, StringComparer.Ordinal).ToArray();
                string[] discardedColumns = testFeatureColumns.Except(featureColumns, StringComparer.Ordinal).ToArray();
                string alignmentMethod = "project-existing-test-columns";
                Guid? alignmentSourceBlobId = null;
                if (missingColumns.Length > 0)
                {
                    byte[] testPreprocessingBytes = await RetryAsync(() => parallelModelBlobClient.DownloadBytesAsync(
                        modelId, testCacheEntry.InputBlobId, encryptionKey), cancellationToken);
                    CsvTable testPreprocessingTable = ParseCsv(testPreprocessingBytes);
                    (testTable, alignmentMethod) = AlignTestFromPreprocessing(testTable,
                        testPreprocessingTable, featureColumns, withoutTarget ? null : testTarget);
                    alignmentSourceBlobId = testCacheEntry.InputBlobId;
                }
                else
                {
                    testTable = ProjectColumns(testTable, withoutTarget ? featureColumns : featureColumns.Append(testTarget!).ToArray());
                }
                testTarget = withoutTarget ? null : testTarget;
                testNeedsUpload = true;
                await SaveAsync("test-feature-alignment", new
                {
                    featureColumns,
                    originalTestFeatureColumns = testFeatureColumns,
                    missingColumns,
                    discardedColumns,
                    alignmentMethod,
                    alignmentSourceBlobId,
                    rows = testTable.Rows.Count
                });
                await SaveArtifactAsync(algorithmDirectory, "inputs/test-aligned.csv", EncodeCsv(testTable), cancellationToken);
            }
            ValidateNumericFeatures(testTable, featureColumns);

            if (!withoutTarget)
                ValidateTargets(trainTable, testTable, trainTarget!, isRegression);
            if (trainNeedsUpload)
            {
                trainTable = withoutTarget ? ProjectColumns(trainTable, featureColumns) : ProjectTrainingTable(trainTable, featureColumns, trainTarget!);
                trainBlobId = await UploadPreparedCsvAsync(parallelModelBlobClient, modelId, encryptionKey,
                    algorithmDirectory, "train", category, algorithm, withoutTarget, trainTable, SaveAsync, cancellationToken);
            }
            if (testNeedsUpload)
            {
                testTable = withoutTarget ? ProjectColumns(testTable, featureColumns) : ProjectTrainingTable(testTable, featureColumns, trainTarget!);
                testBlobId = await UploadPreparedCsvAsync(parallelModelBlobClient, modelId, encryptionKey,
                    algorithmDirectory, "test", category, algorithm, withoutTarget, testTable, SaveAsync, cancellationToken);
            }

            await SaveAsync("training-input", new
            {
                trainBlobId,
                testBlobId,
                featureColumns,
                targetColumn = withoutTarget ? null : trainTarget,
                trainRows = trainTable.Rows.Count,
                testRows = testTable.Rows.Count
            });

            return new PreparedInput(trainBlobId, testBlobId, featureColumns, withoutTarget ? null : trainTarget);
        }

    }
}
