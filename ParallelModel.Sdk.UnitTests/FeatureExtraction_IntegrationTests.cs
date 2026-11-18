using Microsoft.VisualBasic.FileIO;
using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Blob.Models;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.ML.FeatureExtraction.Models;
using ParallelModel.Sdk.ML.FeatureExtraction.Models.Requests;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Text;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests;

public sealed class FeatureExtraction_IntegrationTests
{
    private const string Category = TestResponseWriterHelper.FeatureExtraction;
    private const string TextColumn = "text";
    private const string FileFormat = "csv";
    private const int SampleDocumentCount = 100;
    private const int MaxDocumentLength = 500;

    private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan MinimumSendInterval = TimeSpan.FromSeconds(12);
    private static readonly SemaphoreSlim SendGate = new(1, 1);
    private static DateTimeOffset _lastSent = DateTimeOffset.MinValue;

    private static readonly string[] Algorithms =
    {
        "CountVectorizer", "HashingVectorizer",
        "TfidfTransformer", "TfidfVectorizer"
    };

    private sealed record CompletedJob(
        string Algorithm,
        Guid JobId,
        Guid InputBlobId,
        Guid ArtifactBlobId,
        string ArtifactPath,
        int DownloadedBytes);

    [Fact]
    public async Task OneDatasetThenAllFeatureExtractionAlgorithms()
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

        // DATASET: fetch_20newsgroups was verified against a real Dataset result:
        // its dataset.csv has feature_columns=["text"], target_columns=["target"].
        // Extract dataset.csv, select a small number of nonempty text rows,
        // upload the smaller CSV, and reuse its blob ID across all four jobs.
        int datasetStep = 0;
        string DatasetNext(string stage) =>
            $"FeatureExtraction-Small-Dataset-{++datasetStep:000}-{stage}";

        var datasetRequest = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
        {
            Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
            {
                AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.Fetch20Newsgroups,
                PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                {
                    Subset = "test",
                    Remove = new List<string>(),
                    NRetries = 1,
                    Delay = 1.0
                },
                AllowNetwork = true
            },
            RequestTimeoutSeconds = 1800,
            Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
            {
                Name = "feature-extraction-fetch_20newsgroups.zip",
                Description = "Text dataset for Feature Extraction integration tests",
                RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                Tags = new List<string> { "feature-extraction", "fetch_20newsgroups", "smoke-test" }
            }
        };

        Save(DatasetNext("request"), datasetRequest);
        await WaitToSendAsync(token);
        var datasetSent = await client.DatasetClient.SendAsync(
            modelId, datasetRequest, computeSize, encryptionKey, ApiTimeout, token);
        Save(DatasetNext("send"), datasetSent);
        Assert.Equal("published", datasetSent.Status);
        Assert.NotEqual(Guid.Empty, datasetSent.JobId);

        await PollAsync("dataset", async () =>
        {
            var status = await client.DatasetClient.StatusAsync(
                modelId: modelId,
                jobId: datasetSent.JobId,
                computeSize: computeSize,
                timeout: ApiTimeout,
                cancellationToken: token);
            Save(DatasetNext("status"), status);
            return Assert.IsType<ParallelModelDatasetStatusResponseModel.Success>(status).Status;
        }, DatasetNext, token);

        var datasetResult = await RetryAsync("dataset-result", () =>
            client.DatasetClient.ResultAsync(
                modelId: modelId,
                jobId: datasetSent.JobId,
                computeSize: computeSize,
                inputEncryptionKey: encryptionKey,
                timeout: ApiTimeout,
                cancellationToken: token), DatasetNext, token);

        // Validate the actual result contract; do not assume a text column for
        // other datasets or blindly select a numeric dataset.csv.
        var datasetStats = datasetResult.Stats
            ?? throw new JsonException("Dataset result is missing stats.");
        Assert.Contains(TextColumn, datasetStats.FeatureColumns
            ?? throw new JsonException("Dataset result is missing feature_columns."));

        string datasetCsv = datasetResult.ArtifactFiles?.FirstOrDefault(path =>
            string.Equals(Path.GetFileName(path.Replace('\\', '/')),
                "dataset.csv", StringComparison.OrdinalIgnoreCase))
            ?? throw new JsonException("fetch_20newsgroups result does not list dataset.csv.");

        var datasetExtract = await RetryAsync("dataset-extract", () =>
            client.DatasetClient.ExtractAsync(
                modelId: modelId,
                jobId: datasetSent.JobId,
                filePath: datasetCsv,
                computeSize: computeSize,
                inputEncryptionKey: encryptionKey,
                outputEncryptionKey: encryptionKey,
                timeout: ApiTimeout,
                cancellationToken: token), DatasetNext, token);
        Assert.NotEqual(Guid.Empty, datasetExtract.UploadedBlobId);

        // Create a genuinely small input from the SDK-extracted dataset.csv.
        // Reusing the original (thousands of rows) would still create large feature ZIPs.
        byte[] datasetBytes = await RetryAsync("dataset-download", () =>
            client.DatasetClient.DownloadBytesAsync(
                modelId, datasetSent.JobId, datasetExtract.UploadedBlobId,
                computeSize, encryptionKey, ApiTimeout, token), DatasetNext, token);

        (string smallCsv, int documentCount) = CreateSmallTextCsv(
            datasetBytes, TextColumn, SampleDocumentCount, MaxDocumentLength);
        string inputDirectory = Path.Combine(
            TestResponseWriterHelper.GetOutputDirectory(Category), "artifacts");
        Directory.CreateDirectory(inputDirectory);
        string smallCsvPath = Path.Combine(inputDirectory,
            $"feature-extraction-small-{datasetSent.JobId:N}.csv");
        await File.WriteAllTextAsync(smallCsvPath, smallCsv, new UTF8Encoding(false), token);
        Save(DatasetNext("sample-prepared"), new
        {
            input_csv = smallCsvPath,
            documents = documentCount,
            max_document_characters = MaxDocumentLength,
            bytes = Encoding.UTF8.GetByteCount(smallCsv)
        });

        await WaitToSendAsync(token);
        ParallelModelResponse uploadedSmallCsv = await client.BlobClient.UploadAsync(
            modelId: modelId,
            filePath: smallCsvPath,
            encryptionKey: encryptionKey,
            name: "feature-extraction-small-dataset.csv",
            description: "Small UTF-8 text sample selected from dataset.csv",
            recordType: "Generic",
            accessTier: "Hot",
            tags: new[] { "feature-extraction", "smoke-test", "sample" },
            timeout: ApiTimeout,
            cancellationToken: token);
        ParallelModelResponse<ParallelModelBlobResponseModel> smallUpload =
            uploadedSmallCsv.AsTyped<ParallelModelBlobResponseModel>();
        Save(DatasetNext("sample-upload"), smallUpload);
        Assert.True(smallUpload.Ok, "Uploading the small text CSV failed.");
        Guid inputBlobId = smallUpload.Data?.Id
            ?? throw new JsonException("Small text CSV upload has no blob ID.");
        Assert.NotEqual(Guid.Empty, inputBlobId);

        Save(DatasetNext("input-ready"), new
        {
            dataset_job_id = datasetSent.JobId,
            original_dataset_artifact = datasetCsv,
            original_extracted_blob_id = datasetExtract.UploadedBlobId,
            input_blob_id = inputBlobId,
            sample_csv = smallCsvPath,
            documents = documentCount,
            text_column = TextColumn,
            file_format = FileFormat,
            algorithms = Algorithms
        });

        List<CompletedJob> completed = new();
        List<string> failures = new();

        // Sequential execution: all four use the SAME small uploaded text CSV blob.
        // Do not chain vectorizer outputs into TfidfTransformer: the supplied
        // TfidfTransformer request also accepts a text input and count_params.
        foreach (string algorithm in Algorithms)
        {
            int number = 0;
            string Next(string stage) =>
                $"FeatureExtraction-Small-{algorithm}-{++number:000}-{stage}";

            try
            {
                CompletedJob job = await RunAlgorithmAsync(
                    algorithm, client, modelId, inputBlobId,
                    computeSize, encryptionKey, Next, token);
                completed.Add(job);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                TestResponseWriterHelper.SaveException(
                    Category, Next("error"), ex, source: "live-api");
                failures.Add($"{algorithm}: {ex.Message}");
            }
        }

        Save("FeatureExtraction-Small-999-summary", new
        {
            dataset_jobs = 1,
            dataset_algorithm = DatasetPredefinedValues.DatasetAlgorithmTypes.Fetch20Newsgroups,
            dataset_job_id = datasetSent.JobId,
            dataset_artifact = datasetCsv,
            input_blob_id = inputBlobId,
            sampled_documents = documentCount,
            sample_max_document_characters = MaxDocumentLength,
            feature_extraction_jobs_expected = Algorithms.Length,
            feature_extraction_succeeded = completed.Select(x => x.Algorithm).ToArray(),
            feature_extraction_failed = failures,
            jobs = completed
        });

        Assert.True(failures.Count == 0,
            "Feature Extraction failures: " + string.Join(" | ", failures));
        Assert.Equal(Algorithms.Length, completed.Count);
    }

    // TextFieldParser handles quoted commas, escaped quotes and multiline CSV cells.
    // The sample contains only one CSV column (text), which the extraction worker needs.
    private static (string Csv, int Count) CreateSmallTextCsv(
        byte[] bytes, string columnName, int maxRows, int maxChars)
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

        string[] header = parser.ReadFields()
            ?? throw new FormatException("Dataset CSV has no header.");
        int textIndex = Array.FindIndex(header,
            name => string.Equals(name.Trim().TrimStart('\uFEFF'), columnName,
                StringComparison.Ordinal));
        if (textIndex < 0)
            throw new FormatException($"Dataset CSV does not have '{columnName}'.");

        var result = new StringBuilder("text\n");
        int count = 0;
        while (!parser.EndOfData && count < maxRows)
        {
            string[] fields = parser.ReadFields()
                ?? throw new FormatException("Dataset CSV has an unreadable row.");
            if (fields.Length <= textIndex)
                throw new FormatException("Dataset CSV row is missing the text column.");

            string value = (fields[textIndex] ?? string.Empty).Trim();
            if (value.Length < 5) // skip empty/near-empty documents
                continue;
            if (value.Length > maxChars)
                value = value[..maxChars];

            result.Append('"').Append(value.Replace("\"", "\"\""))
                .Append('"').Append('\n');
            count++;
        }

        if (count < 2)
            throw new FormatException("Dataset has fewer than two usable text documents.");
        return (result.ToString(), count);
    }

    private static async Task<CompletedJob> RunAlgorithmAsync(
        string algorithm,
        ParallelModelClient client,
        Guid modelId,
        Guid inputBlobId,
        string computeSize,
        string encryptionKey,
        Func<string, string> next,
        CancellationToken token)
    {
        await WaitToSendAsync(token);
        ParallelModelFeatureExtractionSendResponseModel sent =
            await SendFeatureExtractionAsync(
                algorithm, client, modelId, inputBlobId,
                computeSize, encryptionKey, next("request"), token);

        Save(next("send"), sent);
        Assert.Equal("published", sent.Status);
        Assert.NotEqual(Guid.Empty, sent.JobId);

        await PollAsync(algorithm, async () =>
        {
            ParallelModelFeatureExtractionStatusResponseModel status =
                await client.FeatureExtractionClient.StatusAsync(
                    modelId: modelId,
                    jobId: sent.JobId,
                    computeSize: computeSize,
                    timeout: ApiTimeout,
                    cancellationToken: token);
            Save(next("status"), status);
            if (status is ParallelModelFeatureExtractionStatusResponseModel.Error error)
                Assert.Fail($"{algorithm} status error: {error.Detail}");
            return Assert.IsType<ParallelModelFeatureExtractionStatusResponseModel.Success>(status).Status;
        }, next, token);

        ParallelModelFeatureExtractionResultResponseModel result =
            await RetryAsync($"{algorithm}-result", () =>
                client.FeatureExtractionClient.ResultAsync(
                    modelId: modelId,
                    jobId: sent.JobId,
                    computeSize: computeSize,
                    inputEncryptionKey: encryptionKey,
                    timeout: ApiTimeout,
                    cancellationToken: token), next, token);

        // One best-effort log request; do not block the workflow for log ingestion.
        try
        {
            var logs = await client.FeatureExtractionClient.LogAsync(
                modelId: modelId,
                jobId: sent.JobId,
                computeSize: computeSize,
                timeout: TimeSpan.FromSeconds(10),
                cancellationToken: token);
            Save(next("log"), logs);
        }
        catch (ParallelModelApiException ex)
        {
            SaveError(next("log-unavailable"), ex);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            Save(next("log-unavailable"), new
            {
                error = ex.Message
            });
        }

        // Never guess an artifact name: extract a path reported by the API.
        string artifactPath = ArtifactPaths(result).FirstOrDefault()
            ?? throw new JsonException($"{algorithm} result has no artifact_files to extract.");

        ParallelModelFeatureExtractionExtractResponseModel extracted =
            await RetryAsync($"{algorithm}-extract", () =>
                client.FeatureExtractionClient.ExtractAsync(
                    modelId: modelId,
                    jobId: sent.JobId,
                    fileName: artifactPath,
                    computeSize: computeSize,
                    inputEncryptionKey: encryptionKey,
                    outputEncryptionKey: encryptionKey,
                    timeout: ApiTimeout,
                    cancellationToken: token), next, token);
        Assert.NotEqual(Guid.Empty, extracted.UploadedBlobId);

        byte[] bytes = await RetryAsync($"{algorithm}-download", () =>
            client.FeatureExtractionClient.DownloadBytesAsync(
                modelId: modelId,
                jobId: sent.JobId,
                blobId: extracted.UploadedBlobId,
                computeSize: computeSize,
                inputEncryptionKey: encryptionKey,
                timeout: ApiTimeout,
                cancellationToken: token), next, token);
        SaveFile(next("download"), Path.GetFileName(artifactPath.Replace('\\', '/')), bytes);

        CompletedJob completed = new(
            algorithm, sent.JobId, inputBlobId,
            extracted.UploadedBlobId, artifactPath, bytes.Length);
        Save(next("completed"), completed);
        return completed;
    }

    private static async Task<ParallelModelFeatureExtractionSendResponseModel>
        SendFeatureExtractionAsync(
            string algorithm, ParallelModelClient client, Guid modelId,
            Guid inputBlobId, string computeSize, string encryptionKey,
            string requestLogName, CancellationToken token)
    {
        switch (algorithm)
        {
            case "CountVectorizer":
                return await SendTypedAsync(client, modelId, requestLogName,
                    new CountVectorizerJobSendRequestModel
                    {
                        Input = new CountVectorizerJobSendRequestModel.CountVectorizerInputModel
                        {
                            InputBlobId = inputBlobId,
                            ClassifierType = "CountVectorizer",
                            ClassifierParams = new CountVectorizerJobSendRequestModel.CountVectorizerClassifierParamsModel
                            {
                                NgramRange = new List<int> { 1, 1 },
                                MinDf = 1,
                                Lowercase = true
                            },
                            TextColumn = TextColumn,
                            FileFormat = FileFormat,
                            Evaluation = new CountVectorizerJobSendRequestModel.CountVectorizerEvaluationModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true
                            },
                            GenerateGraphs = false
                        },
                        Output = CreateOutput(algorithm),
                        RequestTimeoutSeconds = 300
                    }, computeSize, encryptionKey, token);

            case "HashingVectorizer":
                return await SendTypedAsync(client, modelId, requestLogName,
                    new HashingVectorizerJobSendRequestModel
                    {
                        Input = new HashingVectorizerJobSendRequestModel.HashingVectorizerInputModel
                        {
                            InputBlobId = inputBlobId,
                            ClassifierType = "HashingVectorizer",
                            ClassifierParams = new HashingVectorizerJobSendRequestModel.HashingVectorizerClassifierParamsModel
                            {
                                NFeatures = 64,
                                AlternateSign = false,
                                Norm = "l2"
                            },
                            TextColumn = TextColumn,
                            FileFormat = FileFormat,
                            Evaluation = new HashingVectorizerJobSendRequestModel.HashingVectorizerEvaluationModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true
                            },
                            GenerateGraphs = false
                        },
                        Output = CreateOutput(algorithm),
                        RequestTimeoutSeconds = 300
                    }, computeSize, encryptionKey, token);

            case "TfidfTransformer":
                return await SendTypedAsync(client, modelId, requestLogName,
                    new TfidfTransformerJobSendRequestModel
                    {
                        Input = new TfidfTransformerJobSendRequestModel.TfidfTransformerInputModel
                        {
                            InputBlobId = inputBlobId,
                            ClassifierType = "TfidfTransformer",
                            ClassifierParams = new TfidfTransformerJobSendRequestModel.TfidfTransformerClassifierParamsModel
                            {
                                Norm = "l2",
                                UseIdf = true,
                                CountParams = new TfidfTransformerJobSendRequestModel.TfidfTransformerClassifierParamsCountParamsModel
                                {
                                    NgramRange = new List<int> { 1, 1 }
                                }
                            },
                            TextColumn = TextColumn,
                            FileFormat = FileFormat,
                            Evaluation = new TfidfTransformerJobSendRequestModel.TfidfTransformerEvaluationModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true
                            },
                            GenerateGraphs = false
                        },
                        Output = CreateOutput(algorithm),
                        RequestTimeoutSeconds = 300
                    }, computeSize, encryptionKey, token);

            case "TfidfVectorizer":
                return await SendTypedAsync(client, modelId, requestLogName,
                    new TfidfVectorizerJobSendRequestModel
                    {
                        Input = new TfidfVectorizerJobSendRequestModel.TfidfVectorizerInputModel
                        {
                            InputBlobId = inputBlobId,
                            ClassifierType = "TfidfVectorizer",
                            ClassifierParams = new TfidfVectorizerJobSendRequestModel.TfidfVectorizerClassifierParamsModel
                            {
                                NgramRange = new List<int> { 1, 1 },
                                SublinearTf = true,
                                Norm = "l2"
                            },
                            TextColumn = TextColumn,
                            FileFormat = FileFormat,
                            Evaluation = new TfidfVectorizerJobSendRequestModel.TfidfVectorizerEvaluationModel
                            {
                                TestSize = 0.2,
                                RandomState = 42,
                                Shuffle = true
                            },
                            GenerateGraphs = false
                        },
                        Output = CreateOutput(algorithm),
                        RequestTimeoutSeconds = 300
                    }, computeSize, encryptionKey, token);

            default:
                throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm,
                    "Unsupported Feature Extraction algorithm in the generated SDK.");
        }
    }

    private static ParallelModelFeatureExtractionOutputModel CreateOutput(string algorithm) => new()
    {
        Name = $"{algorithm} text features",
        Description = "Text features, fitted transformer and extraction diagnostics.",
        RecordType = "Generic",
        AccessTier = "Hot",
        Tags = new List<string> { "text", "feature-extraction" }
    };

    private static async Task<ParallelModelFeatureExtractionSendResponseModel>
        SendTypedAsync<TRequest>(
            ParallelModelClient client, Guid modelId, string requestLogName,
            TRequest request, string computeSize, string encryptionKey,
            CancellationToken token)
        where TRequest : class, IParallelModelFeatureExtractionSendRequest
    {
        Save(requestLogName, request);
        return await client.FeatureExtractionClient.SendAsync(
            modelId: modelId,
            request: request,
            computeSize: computeSize,
            inputEncryptionKey: encryptionKey,
            outputEncryptionKey: encryptionKey,
            timeout: ApiTimeout,
            cancellationToken: token);
    }

    private static async Task PollAsync(
        string stage, Func<Task<string>> getStatus,
        Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(4);
        for (; ; )
        {
            try
            {
                string status = await getStatus();
                if (IsSuccess(status))
                    return;
                if (IsFailed(status))
                    Assert.Fail($"{stage} job failed with '{status}'");
            }
            catch (ParallelModelApiException ex)
            {
                SaveError(next("status-error"), ex);
                if (!IsTransient(ex))
                    throw;
            }

            if (DateTimeOffset.UtcNow >= deadline)
                throw new TimeoutException($"Timed out waiting for {stage} status.");
            await Task.Delay(PollInterval, token);
        }
    }

    private static async Task<T> RetryAsync<T>(
        string stage, Func<Task<T>> call,
        Func<string, string> next, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(2);
        for (; ; )
        {
            try
            {
                T response = await call();
                if (response is byte[] bytes)
                    Save(next(stage + "-manifest"), new
                    {
                        size_bytes = bytes.Length
                    });
                else
                    Save(next(stage), response!);
                return response;
            }
            catch (ParallelModelApiException ex)
            {
                SaveError(next(stage + "-error"), ex);
                if (!IsTransient(ex))
                    throw;
            }

            if (DateTimeOffset.UtcNow >= deadline)
                throw new TimeoutException($"Timed out waiting for {stage}.");
            await Task.Delay(PollInterval, token);
        }
    }

    // The original simplified integration test locates artifact_files even when
    // a result wrapper nests it in another object.
    private static List<string> ArtifactPaths(object result)
    {
        using JsonDocument document = JsonDocument.Parse(JsonSerializer.Serialize(result));
        return EnumeratePaths(document.RootElement)
            .Distinct(StringComparer.Ordinal).ToList();
    }

    private static IEnumerable<string> EnumeratePaths(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
            yield break;

        if (element.TryGetProperty("artifact_files", out JsonElement files) &&
            files.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in files.EnumerateArray())
                if (item.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(item.GetString()))
                    yield return item.GetString()!;
        }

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
            TimeSpan delay = _lastSent + MinimumSendInterval - DateTimeOffset.UtcNow;
            if (delay > TimeSpan.Zero)
                await Task.Delay(delay, token);
            _lastSent = DateTimeOffset.UtcNow;
        }
        finally
        {
            SendGate.Release();
        }
    }

    private static bool IsSuccess(string? status) =>
        status is not null && (status.Equals("success", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("succeeded", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("completed", StringComparison.OrdinalIgnoreCase));

    private static bool IsFailed(string? status) =>
        status is not null && (status.Equals("error", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("failed", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("cancelled", StringComparison.OrdinalIgnoreCase) ||
        status.Equals("deadletter", StringComparison.OrdinalIgnoreCase));

    private static bool IsTransient(ParallelModelApiException ex) =>
        (int)ex.StatusCode is 404 or 408 or 409 or 429 or >= 500;

    private static void Save(string name, object response) =>
        TestResponseWriterHelper.Save(Category, name, response);

    private static void SaveError(string name, ParallelModelApiException ex) =>
        Save(name, new
        {
            status_code = (int)ex.StatusCode,
            ex.ErrorCode,
            ex.Detail,
            ex.TraceId,
            ex.RequestId,
            ex.ValidationErrors,
            ex.RetryAfter
        });

    private static void SaveFile(string name, string filename, byte[] bytes)
    {
        Assert.NotEmpty(bytes);
        string directory = Path.Combine(
            TestResponseWriterHelper.GetOutputDirectory(Category), "artifacts");
        Directory.CreateDirectory(directory);
        string safeName = new string(filename.Select(c =>
            char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_').ToArray());
        File.WriteAllBytes(Path.Combine(directory, name + "-" + safeName), bytes);
        Save(name + "-manifest", new
        {
            file = safeName,
            bytes = bytes.Length
        });
    }
}
