using Microsoft.VisualBasic.FileIO;
using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Blob.Models;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.ML.FeatureSelection.Models;
using ParallelModel.Sdk.ML.FeatureSelection.Models.Requests;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Globalization;
using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests;

// Live integration test. Runs two small scikit-learn dataset jobs, then all 17
// Feature Selection algorithms. No ModelSelection/Impute/Preprocessing/FeatureExtraction
// jobs are needed: both datasets contain complete numeric features.
public sealed class FeatureSelection_IntegrationTests
{
    private const string Category = TestResponseWriterHelper.FeatureSelection;
    private const int FeatureCount = 8;
    private const int MaxRows = 200;
    private const string FileFormat = "csv";

    private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan MinimumSendInterval = TimeSpan.FromSeconds(12);
    private static readonly SemaphoreSlim SendGate = new(1, 1);
    private static DateTimeOffset _lastSent = DateTimeOffset.MinValue;

    private static readonly string[] ClassificationAlgorithms =
    [
        "VarianceThreshold", "chi2", "f_classif", "mutual_info_classif",
        "GenericUnivariateSelect", "SelectKBest", "SelectPercentile",
        "SelectFpr", "SelectFdr", "SelectFwe", "SelectFromModel",
        "RFE", "RFECV", "SequentialFeatureSelector"
    ];

    private static readonly string[] RegressionAlgorithms =
    [
        "f_regression", "r_regression", "mutual_info_regression"
    ];

    private sealed record PreparedDataset(
        string Profile, string Algorithm, Guid DatasetJobId,
        Guid InputBlobId, string[] FeatureColumns, string TargetColumn,
        int RowCount, string CsvPath);

    private sealed record CompletedJob(
        string Algorithm, string DatasetProfile, Guid JobId,
        Guid InputBlobId, Guid ArtifactBlobId,
        string ArtifactPath, int DownloadedBytes);

    [Fact]
    public async Task TwoSmallDatasetsThenAllFeatureSelectionAlgorithms()
    {
        TestEnvironmentHelper.LoadEnvIfAvailable();
        CancellationToken token = TestContext.Current.CancellationToken;
        Guid modelId = TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
        string computeSize = TestEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
        string encryptionKey = TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");

        ParallelModelClient client = new(new DefaultParallelModelAuthenticationOptions
        {
            Region = TestEnvironmentHelper.Required("PARALLELMODEL_REGION"),
            ClientId = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
            ClientSecret = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
            Timeout = ApiTimeout,
            AutoRefreshToken = true,
            RefreshBeforeExpiry = TimeSpan.FromMinutes(2),
            RetryOnUnauthorized = true,
            MaxRetries = 2
        });

        // Wine: classification labels and nonnegative numeric features (chi2-safe).
        // Diabetes: continuous regression target. Both load locally in scikit-learn.
        // We retain at most 200 rows and eight features in each uploaded CSV.
        PreparedDataset classification = await PrepareDatasetAsync(
            "classification", "load_wine", "label", client,
            modelId, computeSize, encryptionKey, token);
        PreparedDataset regression = await PrepareDatasetAsync(
            "regression", "load_diabetes", "target_regression", client,
            modelId, computeSize, encryptionKey, token);

        List<CompletedJob> completed = [];
        List<string> failures = [];

        foreach ((PreparedDataset dataset, string[] algorithms) in new[]
        {
            (classification, ClassificationAlgorithms),
            (regression, RegressionAlgorithms)
        })
        {
            foreach (string algorithm in algorithms)
            {
                int number = 0;
                string Next(string stage) =>
                    $"FeatureSelection-{dataset.Profile}-{algorithm}-{++number:000}-{stage}";
                try
                {
                    completed.Add(await RunAlgorithmAsync(
                        algorithm, dataset, client, modelId, computeSize,
                        encryptionKey, Next, token));
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    TestResponseWriterHelper.SaveException(
                        Category, Next("error"), ex, source: "live-api");
                    failures.Add($"{dataset.Profile}/{algorithm}: {ex.Message}");
                }
            }
        }

        Save("FeatureSelection-999-summary", new
        {
            expected_dataset_jobs = 2,
            expected_feature_selection_jobs =
                ClassificationAlgorithms.Length + RegressionAlgorithms.Length,
            datasets = new[]
            {
                new { classification.Profile, classification.Algorithm,
                    classification.DatasetJobId, classification.InputBlobId,
                    classification.RowCount, classification.FeatureColumns,
                    classification.TargetColumn },
                new { regression.Profile, regression.Algorithm,
                    regression.DatasetJobId, regression.InputBlobId,
                    regression.RowCount, regression.FeatureColumns,
                    regression.TargetColumn }
            },
            succeeded = completed.Select(j => j.Algorithm).ToArray(),
            failed = failures,
            jobs = completed
        });

        Assert.True(failures.Count == 0,
            "Feature Selection failures: " + string.Join(" | ", failures));
        Assert.Equal(17, completed.Count);
    }

    private static async Task<PreparedDataset> PrepareDatasetAsync(
        string profile, string datasetAlgorithm, string targetColumn,
        ParallelModelClient client, Guid modelId, string computeSize,
        string encryptionKey, CancellationToken token)
    {
        int number = 0;
        string Next(string stage) =>
            $"FeatureSelection-Dataset-{profile}-{++number:000}-{stage}";

        var request = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
        {
            Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
            {
                AlgorithmType = datasetAlgorithm,
                PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                AlgorithmParams = new ScikitLearnDatasetAlgorithmParams(),
                AllowNetwork = false
            },
            RequestTimeoutSeconds = 300,
            Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
            {
                Name = $"feature-selection-{datasetAlgorithm}.zip",
                Description = $"Small {profile} dataset for Feature Selection tests",
                RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                Tags = ["feature-selection", datasetAlgorithm, "integration-test"]
            }
        };

        Save(Next("request"), request);
        await WaitToSendAsync(token);
        var sent = await client.DatasetClient.SendAsync(
            modelId, request, computeSize, encryptionKey, ApiTimeout, token);
        Save(Next("send"), sent);
        Assert.Equal("published", sent.Status);
        Assert.NotEqual(Guid.Empty, sent.JobId);

        await PollAsync($"{profile} dataset", async () =>
        {
            ParallelModelDatasetStatusResponseModel status =
                await client.DatasetClient.StatusAsync(
                    modelId: modelId,
                    jobId: sent.JobId,
                    computeSize: computeSize,
                    timeout: ApiTimeout,
                    cancellationToken: token);
            Save(Next("status"), status);
            return status is ParallelModelDatasetStatusResponseModel.Success success
                ? success.Status : "error";
        }, Next, token);

        var result = await RetryAsync($"{profile}-dataset-result", () =>
            client.DatasetClient.ResultAsync(
                modelId: modelId,
                jobId: sent.JobId,
                computeSize: computeSize,
                inputEncryptionKey: encryptionKey,
                timeout: ApiTimeout,
                cancellationToken: token), Next, token);

        string datasetCsv = result.ArtifactFiles?.FirstOrDefault(path =>
            string.Equals(Path.GetFileName(path.Replace('\\', '/')),
                "dataset.csv", StringComparison.OrdinalIgnoreCase))
            ?? throw new JsonException($"{datasetAlgorithm} result does not list dataset.csv.");

        var extracted = await RetryAsync($"{profile}-dataset-extract", () =>
            client.DatasetClient.ExtractAsync(
                modelId: modelId,
                jobId: sent.JobId,
                filePath: datasetCsv,
                computeSize: computeSize,
                inputEncryptionKey: encryptionKey,
                outputEncryptionKey: encryptionKey,
                timeout: ApiTimeout,
                cancellationToken: token), Next, token);
        Assert.NotEqual(Guid.Empty, extracted.UploadedBlobId);

        byte[] datasetBytes = await RetryAsync($"{profile}-dataset-download", () =>
            client.DatasetClient.DownloadBytesAsync(
                modelId, sent.JobId, extracted.UploadedBlobId,
                computeSize, encryptionKey, ApiTimeout, token), Next, token);

        (string csv, string[] features, int rows, string[] originalColumns) =
            PrepareSmallNumericCsv(datasetBytes, targetColumn, FeatureCount, MaxRows,
                result.Stats?.FeatureColumns?.ToArray());
        string directory = Path.Combine(
            TestResponseWriterHelper.GetOutputDirectory(Category), "artifacts");
        Directory.CreateDirectory(directory);
        string csvPath = Path.Combine(directory,
            $"feature-selection-{profile}-{sent.JobId:N}.csv");
        await File.WriteAllTextAsync(csvPath, csv, new UTF8Encoding(false), token);
        Save(Next("sample-prepared"), new
        {
            file = csvPath, rows, original_feature_columns = originalColumns,
            normalized_feature_columns = features, target_column = targetColumn,
            bytes = Encoding.UTF8.GetByteCount(csv)
        });

        // A tiny numeric CSV is uploaded instead of the original Dataset ZIP.
        await WaitToSendAsync(token);
        ParallelModelResponse response = await client.BlobClient.UploadAsync(
            modelId: modelId,
            filePath: csvPath,
            encryptionKey: encryptionKey,
            name: $"feature-selection-{profile}.csv",
            description: $"8-feature {profile} sample from {datasetAlgorithm}",
            recordType: "Generic",
            accessTier: "Hot",
            tags: ["feature-selection", profile, "integration-test"],
            timeout: ApiTimeout,
            cancellationToken: token);
        ParallelModelResponse<ParallelModelBlobResponseModel> upload =
            response.AsTyped<ParallelModelBlobResponseModel>();
        Save(Next("sample-upload"), upload);
        Assert.True(upload.Ok, $"Uploading {profile} numeric CSV failed.");
        Guid blobId = upload.Data?.Id
            ?? throw new JsonException($"{profile} sample upload has no blob ID.");
        Assert.NotEqual(Guid.Empty, blobId);

        return new PreparedDataset(profile, datasetAlgorithm, sent.JobId,
            blobId, features, targetColumn, rows, csvPath);
    }

    // Re-headers numeric columns consistently as feature_1..feature_8.
    // Wine's classification features are min-max scaled locally to [0,1];
    // this guarantees valid nonnegative inputs for chi2 and aids LogisticRegression.
    // Scaling here is purely for a smoke/integration test, not model evaluation.
    private static (string Csv, string[] Features, int Rows, string[] OriginalColumns)
        PrepareSmallNumericCsv(byte[] bytes, string targetColumn, int featureCount, int maxRows,
            IReadOnlyList<string>? reportedFeatures)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var reader = new StreamReader(stream, new UTF8Encoding(false, true),
            detectEncodingFromByteOrderMarks: true);
        using var parser = new TextFieldParser(reader)
        {
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");

        string[] headers = parser.ReadFields()
            ?? throw new FormatException("Dataset CSV has no header.");
        headers = headers.Select(h => h.Trim().TrimStart('\uFEFF')).ToArray();
        int targetIndex = Array.FindIndex(headers, h =>
            h.Equals("target", StringComparison.OrdinalIgnoreCase));
        if (targetIndex < 0)
            throw new FormatException(
                "Expected a 'target' column in load_wine/load_diabetes dataset.csv. " +
                "Actual columns: " + string.Join(", ", headers));

        // Prefer the Dataset API's declared feature columns over incidental CSV
        // columns such as exported indices. Fail rather than silently swapping
        // in unexpected columns when the published contract is inconsistent.
        int[] selected;
        if (reportedFeatures is { Count: > 0 })
        {
            selected = reportedFeatures.Take(featureCount).Select(column =>
            {
                int index = Array.FindIndex(headers, h =>
                    h.Equals(column, StringComparison.Ordinal));
                if (index < 0)
                    throw new FormatException(
                        $"Dataset says feature '{column}' exists, but CSV has no such column.");
                if (index == targetIndex)
                    throw new FormatException("Target column was also declared as a feature.");
                return index;
            }).ToArray();
        }
        else
        {
            selected = Enumerable.Range(0, headers.Length)
                .Where(i => i != targetIndex &&
                    !headers[i].StartsWith("Unnamed:", StringComparison.OrdinalIgnoreCase) &&
                    !headers[i].Equals("index", StringComparison.OrdinalIgnoreCase))
                .Take(featureCount).ToArray();
        }
        if (selected.Length != featureCount)
            throw new FormatException(
                $"Expected {featureCount} feature columns; found {selected.Length}.");

        List<double[]> values = [];
        while (!parser.EndOfData && values.Count < maxRows)
        {
            string[] fields = parser.ReadFields()
                ?? throw new FormatException("Dataset CSV contains an unreadable row.");
            if (fields.Length != headers.Length)
                throw new FormatException("Dataset CSV row does not match its header width.");

            double[] row = new double[featureCount + 1];
            for (int j = 0; j < selected.Length; j++)
                row[j] = ParseFinite(fields[selected[j]], headers[selected[j]]);
            row[featureCount] = ParseFinite(fields[targetIndex], headers[targetIndex]);
            values.Add(row);
        }
        if (values.Count < 30)
            throw new FormatException("Dataset has fewer than 30 valid numeric rows.");
        if (values.Select(row => row[featureCount]).Distinct().Count() < 2)
            throw new FormatException("Dataset target column must have distinct values.");

        double[] min = Enumerable.Range(0, featureCount)
            .Select(j => values.Min(row => row[j])).ToArray();
        double[] max = Enumerable.Range(0, featureCount)
            .Select(j => values.Max(row => row[j])).ToArray();

        string[] normalizedColumns = Enumerable.Range(1, featureCount)
            .Select(j => $"feature_{j}").ToArray();
        var csv = new StringBuilder();
        csv.AppendJoin(',', normalizedColumns).Append(',').Append(targetColumn).Append('\n');
        foreach (double[] row in values)
        {
            for (int j = 0; j < featureCount; j++)
            {
                if (j > 0) csv.Append(',');
                double scaled = max[j] > min[j]
                    ? (row[j] - min[j]) / (max[j] - min[j]) : 0.0;
                csv.Append(scaled.ToString("G17", CultureInfo.InvariantCulture));
            }
            csv.Append(',')
                .Append(row[featureCount].ToString("G17", CultureInfo.InvariantCulture))
                .Append('\n');
        }
        return (csv.ToString(), normalizedColumns, values.Count,
            selected.Select(i => headers[i]).ToArray());
    }

    private static double ParseFinite(string raw, string column)
    {
        if (!double.TryParse(raw.Trim(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out double value) ||
            double.IsNaN(value) || double.IsInfinity(value))
            throw new FormatException($"Column '{column}' has a missing/non-numeric value.");
        return value;
    }

    private static async Task<CompletedJob> RunAlgorithmAsync(
        string algorithm, PreparedDataset dataset, ParallelModelClient client,
        Guid modelId, string computeSize, string encryptionKey,
        Func<string, string> next, CancellationToken token)
    {
        string requestJson = BuildRequestJson(algorithm, dataset);
        await WaitToSendAsync(token);
        ParallelModelFeatureSelectionSendResponseModel sent =
            await SendFeatureSelectionAsync(algorithm, requestJson, client,
                modelId, computeSize, encryptionKey, next("request"), token);
        Save(next("send"), sent);
        Assert.Equal("published", sent.Status);
        Assert.NotEqual(Guid.Empty, sent.JobId);

        await PollAsync(algorithm, async () =>
        {
            ParallelModelFeatureSelectionStatusResponseModel status =
                await client.FeatureSelectionClient.StatusAsync(
                    modelId: modelId, jobId: sent.JobId,
                    computeSize: computeSize, timeout: ApiTimeout,
                    cancellationToken: token);
            Save(next("status"), status);
            if (status is ParallelModelFeatureSelectionStatusResponseModel.Error error)
                Assert.Fail($"{algorithm} status error: {error.Detail}");
            var success = Assert.IsType<ParallelModelFeatureSelectionStatusResponseModel.Success>(status);
            if (IsFailed(success.Status))
                Assert.Fail($"{algorithm} failed: {success.Status}; " +
                    $"{success.DeadLetterReason}: {success.DeadLetterErrorDescription}");
            return success.Status;
        }, next, token);

        ParallelModelFeatureSelectionResultResponseModel result =
            await RetryAsync($"{algorithm}-result", () =>
                client.FeatureSelectionClient.ResultAsync(
                    modelId: modelId, jobId: sent.JobId,
                    computeSize: computeSize, inputEncryptionKey: encryptionKey,
                    timeout: ApiTimeout, cancellationToken: token), next, token);

        // Like FeatureExtraction tests, fetch logs once; delayed log ingestion
        // must not turn a successfully completed ML job into a failure.
        try
        {
            var logs = await client.FeatureSelectionClient.LogAsync(
                modelId: modelId, jobId: sent.JobId,
                computeSize: computeSize, timeout: TimeSpan.FromSeconds(10),
                cancellationToken: token);
            Save(next("log"), logs);
        }
        catch (ParallelModelApiException ex)
        {
            SaveError(next("log-unavailable"), ex);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            Save(next("log-unavailable"), new { error = ex.Message });
        }

        // Do not assume a fixed artifact: use a path reported in result.json.
        // Prefer small CSV files, particularly feature_scores.csv.
        string path = ArtifactPaths(result)
            .OrderBy(p => Path.GetFileName(p.Replace('\\', '/'))
                .Equals("feature_scores.csv", StringComparison.OrdinalIgnoreCase) ? 0
                : p.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) ? 1
                : p.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? 2 : 3)
            .FirstOrDefault()
            ?? throw new JsonException($"{algorithm} result has no artifact_files.");

        ParallelModelFeatureSelectionExtractResponseModel extracted =
            await RetryAsync($"{algorithm}-extract", () =>
                client.FeatureSelectionClient.ExtractAsync(
                    modelId: modelId, jobId: sent.JobId, fileName: path,
                    computeSize: computeSize, inputEncryptionKey: encryptionKey,
                    outputEncryptionKey: encryptionKey,
                    timeout: ApiTimeout, cancellationToken: token), next, token);
        Assert.NotEqual(Guid.Empty, extracted.UploadedBlobId);

        byte[] artifact = await RetryAsync($"{algorithm}-download", () =>
            client.FeatureSelectionClient.DownloadBytesAsync(
                modelId: modelId, jobId: sent.JobId,
                blobId: extracted.UploadedBlobId, computeSize: computeSize,
                inputEncryptionKey: encryptionKey, timeout: ApiTimeout,
                cancellationToken: token), next, token);
        SaveFile(next("download"), Path.GetFileName(path.Replace('\\', '/')), artifact);

        CompletedJob completed = new(algorithm, dataset.Profile, sent.JobId,
            dataset.InputBlobId, extracted.UploadedBlobId, path, artifact.Length);
        Save(next("completed"), completed);
        return completed;
    }

    // The supplied FeatureSelection job-send examples determine these exact
    // parameter shapes. Keep the request envelope identical for each algorithm.
    private static string BuildRequestJson(string algorithm, PreparedDataset dataset)
    {
        object algorithmParams = algorithm switch
        {
            "VarianceThreshold" => new { threshold = 0.01 },
            "chi2" or "f_classif" => new Dictionary<string, object>(),
            "f_regression" or "r_regression" => new { center = true, force_finite = true },
            "mutual_info_classif" or "mutual_info_regression" =>
                new { n_neighbors = 3, random_state = 42 },
            "GenericUnivariateSelect" =>
                new { score_func = "f_classif", mode = "k_best", param = 3 },
            "SelectKBest" => new { score_func = "f_classif", k = 3 },
            "SelectPercentile" => new { score_func = "f_classif", percentile = 50 },
            "SelectFpr" => new { score_func = "f_classif", alpha = 0.05 },
            "SelectFdr" => new { score_func = "f_classif", alpha = 0.2 },
            "SelectFwe" => new { score_func = "f_classif", alpha = 0.05 },
            "SelectFromModel" => new
            {
                estimator = new
                {
                    type = "RandomForestClassifier",
                    @params = new { n_estimators = 30, random_state = 42 }
                },
                threshold = "mean"
            },
            "RFE" => new
            {
                estimator = new
                {
                    type = "LogisticRegression",
                    @params = new { max_iter = 250, random_state = 42 }
                },
                n_features_to_select = 3,
                step = 1
            },
            "RFECV" => new
            {
                estimator = new
                {
                    type = "LogisticRegression",
                    @params = new { max_iter = 250, random_state = 42 }
                },
                cv = 3,
                scoring = "accuracy",
                step = 1,
                min_features_to_select = 2
            },
            "SequentialFeatureSelector" => new
            {
                estimator = new
                {
                    type = "LogisticRegression",
                    @params = new { max_iter = 250, random_state = 42 }
                },
                n_features_to_select = 3,
                cv = 3,
                direction = "forward"
            },
            _ => throw new ArgumentOutOfRangeException(
                nameof(algorithm), algorithm, "Unsupported Feature Selection algorithm.")
        };

        return JsonSerializer.Serialize(new
        {
            input = new
            {
                input_blob_id = dataset.InputBlobId,
                file_format = FileFormat,
                data_type = "numeric_table",
                feature_columns = dataset.FeatureColumns,
                algorithm_type = algorithm,
                algorithm_params = algorithmParams,
                evaluation = new
                {
                    test_size = 0.2,
                    random_state = 42,
                    shuffle = true,
                    stratify = false
                },
                generate_graphs = false,
                target_column = algorithm == "VarianceThreshold"
                    ? null : dataset.TargetColumn
            },
            request_timeout_seconds = 300,
            output = new
            {
                name = $"feature-selection-{algorithm}",
                description = $"scikit-learn {algorithm} integration-test output",
                record_type = "Generic",
                access_tier = "Hot",
                tags = new[] { "feature-selection", algorithm.ToLowerInvariant(), "integration-test" }
            }
        });
    }

    private static Task<ParallelModelFeatureSelectionSendResponseModel>
        SendFeatureSelectionAsync(
        string algorithm, string requestJson, ParallelModelClient client,
        Guid modelId, string computeSize, string encryptionKey,
        string requestLogName, CancellationToken token) => algorithm switch
    {
        "VarianceThreshold" => SendTypedAsync<VarianceThresholdJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "chi2" => SendTypedAsync<Chi2JobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "f_classif" => SendTypedAsync<FClassifJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "f_regression" => SendTypedAsync<FRegressionJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "r_regression" => SendTypedAsync<RRegressionJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "mutual_info_classif" => SendTypedAsync<MutualInfoClassifJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "mutual_info_regression" => SendTypedAsync<MutualInfoRegressionJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "GenericUnivariateSelect" => SendTypedAsync<GenericUnivariateSelectJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "SelectKBest" => SendTypedAsync<SelectKBestJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "SelectPercentile" => SendTypedAsync<SelectPercentileJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "SelectFpr" => SendTypedAsync<SelectFprJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "SelectFdr" => SendTypedAsync<SelectFdrJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "SelectFwe" => SendTypedAsync<SelectFweJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "SelectFromModel" => SendTypedAsync<SelectFromModelJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "RFE" => SendTypedAsync<RFEJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "RFECV" => SendTypedAsync<RFECVJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        "SequentialFeatureSelector" => SendTypedAsync<SequentialFeatureSelectorJobSendRequestModel>(
            client, modelId, requestJson, computeSize, encryptionKey, requestLogName, token),
        _ => throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm,
            "Unsupported Feature Selection request type.")
    };

    private static async Task<ParallelModelFeatureSelectionSendResponseModel>
        SendTypedAsync<TRequest>(
        ParallelModelClient client, Guid modelId, string requestJson,
        string computeSize, string encryptionKey, string requestLogName,
        CancellationToken token)
        where TRequest : class, IParallelModelFeatureSelectionSendRequest
    {
        TRequest request = JsonSerializer.Deserialize<TRequest>(requestJson)
            ?? throw new JsonException($"Cannot deserialize {typeof(TRequest).Name} request.");
        Save(requestLogName, request);
        return await client.FeatureSelectionClient.SendAsync(
            modelId: modelId, request: request,
            computeSize: computeSize, inputEncryptionKey: encryptionKey,
            outputEncryptionKey: encryptionKey, timeout: ApiTimeout,
            cancellationToken: token);
    }

    private static async Task PollAsync(string stage,
        Func<Task<string>> getStatus, Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(6);
        for (;;)
        {
            try
            {
                string status = await getStatus();
                if (IsSuccess(status)) return;
                if (IsFailed(status)) Assert.Fail($"{stage} job ended with '{status}'.");
            }
            catch (ParallelModelApiException ex)
            {
                SaveError(next("status-error"), ex);
                if (!IsTransient(ex)) throw;
            }
            if (DateTimeOffset.UtcNow >= deadline)
                throw new TimeoutException($"Timed out waiting for {stage} status.");
            await Task.Delay(PollInterval, token);
        }
    }

    private static async Task<T> RetryAsync<T>(string stage, Func<Task<T>> call,
        Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(2);
        for (;;)
        {
            try
            {
                T response = await call();
                if (response is byte[] bytes)
                    Save(next(stage + "-manifest"), new { size_bytes = bytes.Length });
                else
                    Save(next(stage), response!);
                return response;
            }
            catch (ParallelModelApiException ex)
            {
                SaveError(next(stage + "-error"), ex);
                if (!IsTransient(ex)) throw;
            }
            if (DateTimeOffset.UtcNow >= deadline)
                throw new TimeoutException($"Timed out waiting for {stage}.");
            await Task.Delay(PollInterval, token);
        }
    }

    private static List<string> ArtifactPaths(object result)
    {
        using JsonDocument doc = JsonDocument.Parse(JsonSerializer.Serialize(result));
        return EnumeratePaths(doc.RootElement).Distinct(StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<string> EnumeratePaths(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object) yield break;
        if (element.TryGetProperty("artifact_files", out JsonElement files) &&
            files.ValueKind == JsonValueKind.Array)
            foreach (JsonElement item in files.EnumerateArray())
                if (item.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(item.GetString()))
                    yield return item.GetString()!;
        foreach (JsonProperty property in element.EnumerateObject())
            if (property.Value.ValueKind == JsonValueKind.Object)
                foreach (string path in EnumeratePaths(property.Value))
                    yield return path;
    }

    private static async Task WaitToSendAsync(CancellationToken token)
    {
        await SendGate.WaitAsync(token);
        try
        {
            TimeSpan remaining = _lastSent + MinimumSendInterval - DateTimeOffset.UtcNow;
            if (remaining > TimeSpan.Zero)
                await Task.Delay(remaining, token);
            _lastSent = DateTimeOffset.UtcNow;
        }
        finally { SendGate.Release(); }
    }

    private static bool IsSuccess(string? status) => status is not null &&
        (status.Equals("success", StringComparison.OrdinalIgnoreCase) ||
         status.Equals("succeeded", StringComparison.OrdinalIgnoreCase) ||
         status.Equals("completed", StringComparison.OrdinalIgnoreCase));

    private static bool IsFailed(string? status) => status is not null &&
        (status.Equals("error", StringComparison.OrdinalIgnoreCase) ||
         status.Equals("failed", StringComparison.OrdinalIgnoreCase) ||
         status.Equals("cancelled", StringComparison.OrdinalIgnoreCase) ||
         status.Equals("deadletter", StringComparison.OrdinalIgnoreCase) ||
         status.Equals("dead-lettered", StringComparison.OrdinalIgnoreCase));

    private static bool IsTransient(ParallelModelApiException ex) =>
        (int)ex.StatusCode is 404 or 408 or 409 or 429 or >= 500;

    private static void Save(string name, object response) =>
        TestResponseWriterHelper.Save(Category, name, response);

    private static void SaveError(string name, ParallelModelApiException ex) =>
        Save(name, new
        {
            status_code = (int)ex.StatusCode,
            ex.ErrorCode, ex.Detail, ex.TraceId, ex.RequestId,
            ex.ValidationErrors, ex.RetryAfter
        });

    private static void SaveFile(string name, string fileName, byte[] bytes)
    {
        Assert.NotEmpty(bytes);
        string directory = Path.Combine(
            TestResponseWriterHelper.GetOutputDirectory(Category), "artifacts");
        Directory.CreateDirectory(directory);
        string safeName = new string(fileName.Select(c =>
            char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_').ToArray());
        string output = Path.Combine(directory, name + "-" + safeName);
        File.WriteAllBytes(output, bytes);
        Save(name + "-manifest", new { file = output, bytes = bytes.Length });
    }
}
