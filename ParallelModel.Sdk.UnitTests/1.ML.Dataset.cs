using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.ML.Dataset.Models;
using ParallelModel.Sdk.UnitTests.Cache;
using ParallelModel.Sdk.UnitTests.Helpers;
using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests
{
    [Collection("Dataset")]
    public sealed class Dataset
    {
        private static readonly SharedSendThrottle sendThrottle = new(TimeSpan.FromSeconds(12));

        [Theory]
        [MemberData(nameof(DatasetRequests))]
        public async Task Run(
            string name,
            ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams> datasetJobRequest)
        {
            // 1. Initialise the client and output paths.
            SharedEnvironmentHelper.LoadEnvIfAvailable();
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            Guid modelId = SharedEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
            string computeSize = SharedEnvironmentHelper.Required("PARALLELMODEL_COMPUTE_SIZE");
            string encryptionKey = SharedEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");
            TimeSpan apiRequestTimeout = TimeSpan.FromSeconds(300);
            TimeSpan pollingInterval = TimeSpan.FromSeconds(30);
            ParallelModelClient parallelModelClient = new(new DefaultParallelModelAuthenticationOptions
            {
                Region = SharedEnvironmentHelper.Required("PARALLELMODEL_REGION"),
                ClientId = SharedEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
                ClientSecret = SharedEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
                Timeout = TimeSpan.FromSeconds(90)
            });

            string outputRoot = SharedEnvironmentHelper.OutputDirectory;
            string runId = Guid.NewGuid().ToString("N");
            string outputDirectory = Path.Combine(outputRoot, "datasets", name, runId);
            string cacheDirectory = SharedEnvironmentHelper.CacheDirectory;
            Directory.CreateDirectory(Path.Combine(outputDirectory, "artifacts"));
            int responseFileNumber = 0;

            // 2. Send the dataset request and save the original SDK response.
            await sendThrottle.WaitForSendSlotAsync(cancellationToken);
            ParallelModelDatasetSendResponseModel<ScikitLearnDatasetAlgorithmParams> sendResponse =
                await RequestAsync("send", async () => await parallelModelClient.DatasetClient.SendAsync(
                    modelId: modelId, request: datasetJobRequest, computeSize: computeSize,
                    outputEncryptionKey: encryptionKey, timeout: apiRequestTimeout,
                    cancellationToken: cancellationToken));
            Guid jobId = sendResponse.JobId;

            // 3. Poll status and save every response until the job reaches a terminal state.
            DateTimeOffset statusDeadline = DateTimeOffset.UtcNow
                .AddSeconds(Math.Max(300, datasetJobRequest.RequestTimeoutSeconds ?? 300) + 120);
            for (int attempt = 1; ; attempt++)
            {
                ParallelModelDatasetStatusResponseModel statusResponse = await RequestAsync(
                    $"status-{attempt:000}", async () => await parallelModelClient.DatasetClient.StatusAsync(
                        modelId: modelId, jobId: jobId, computeSize: computeSize,
                        timeout: apiRequestTimeout, cancellationToken: cancellationToken));

                // Operational routing only: no assertions or response-content verification.
                if (statusResponse is not ParallelModelDatasetStatusResponseModel.Success status)
                    throw new InvalidOperationException($"Job {jobId} returned a status API error. See saved response.");
                string? jobStatus = status.Status?.ToLowerInvariant();
                if (jobStatus is "success" or "succeeded" or "completed")
                    break;
                if (jobStatus is "error" or "failed" or "cancelled" or "canceled" or "deadletter" or "dead-lettered" or "deadlettered")
                    throw new InvalidOperationException($"Job {jobId} ended with status '{status.Status}'. See saved response.");
                if (DateTimeOffset.UtcNow >= statusDeadline)
                    throw new TimeoutException($"Status polling expired for job {jobId}.");
                await Task.Delay(pollingInterval, cancellationToken);
            }

            // 4. Retrieve logs once successfully; save any failed attempts as diagnostics.
            try
            {
                await RequestAsync("logs", async () => await parallelModelClient.DatasetClient.LogAsync(
                    modelId: modelId, jobId: jobId, computeSize: computeSize,
                    timeout: apiRequestTimeout, cancellationToken: cancellationToken), maximumAttempts: 10);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested && IsTransient(exception))
            {
                // Logs may be temporarily unavailable; the result can still be retrieved.
            }

            // 5. Retrieve the result and save it without projecting it into a new model.
            ParallelModelDatasetResultResponseModel resultResponse = await RequestAsync("result",
                async () => await parallelModelClient.DatasetClient.ResultAsync(
                    modelId: modelId, jobId: jobId, computeSize: computeSize,
                    inputEncryptionKey: encryptionKey, timeout: apiRequestTimeout,
                    cancellationToken: cancellationToken), maximumAttempts: int.MaxValue,
                retryDeadline: DateTimeOffset.UtcNow.AddMinutes(5));

            // 6. Extract every artifact and save each extract response.
            IReadOnlyList<string>? returnedArtifactFiles = resultResponse.ArtifactFiles;
            IReadOnlyList<string> artifactFiles = returnedArtifactFiles ?? Array.Empty<string>();
            List<DatasetArtifactCacheEntry> extractedArtifacts = new();
            for (int index = 0; index < artifactFiles.Count; index++)
            {
                string artifactPath = artifactFiles[index];
                ParallelModelDatasetExtractResponseModel extractResponse = await RequestAsync(
                    $"extract-{index + 1:000}", async () => await parallelModelClient.DatasetClient.ExtractAsync(
                        modelId: modelId, jobId: jobId, filePath: artifactPath, computeSize: computeSize,
                        inputEncryptionKey: encryptionKey, outputEncryptionKey: encryptionKey,
                        timeout: apiRequestTimeout, cancellationToken: cancellationToken), maximumAttempts: 5);
                extractedArtifacts.Add(new DatasetArtifactCacheEntry(artifactPath, extractResponse.UploadedBlobId));
            }

            // 7. Save dataset-specific cache metadata, before local downloads.
            DatasetCacheEntry cacheEntry = new(name, datasetJobRequest.Input.AlgorithmType,
                modelId, jobId, runId, extractedArtifacts);
            await SharedCacheHelper.UpdateAsync<List<DatasetCacheEntry>>(
                cacheDirectory, DatasetCacheEntry.FileName, existingEntries =>
                {
                    List<DatasetCacheEntry> entries = existingEntries ?? new();
                    entries.RemoveAll(entry => entry.ModelId == modelId && entry.Dataset == name);
                    entries.Add(cacheEntry);
                    return entries;
                }, cancellationToken);

            // 8. Download and save every artifact exactly as returned (no file-content checks).
            for (int index = 0; index < extractedArtifacts.Count; index++)
            {
                DatasetArtifactCacheEntry artifact = extractedArtifacts[index];
                byte[] downloadedBytes = await RequestAsync($"download-{index + 1:000}",
                    async () => await parallelModelClient.DatasetClient.DownloadBytesAsync(
                        modelId: modelId, jobId: jobId, datasetBlobId: artifact.BlobId,
                        computeSize: computeSize, inputEncryptionKey: encryptionKey,
                        timeout: apiRequestTimeout, cancellationToken: cancellationToken),
                    maximumAttempts: 5, saveJson: false);
                await SharedArtifactHelper.SaveAsync(outputDirectory, index + 1,
                    artifact.ArtifactPath, downloadedBytes, cancellationToken);
            }

            // Request execution stays local to Run. Storage helpers know nothing about jobs.
            async Task<T> RequestAsync<T>(string stage, Func<Task<T>> request,
                int maximumAttempts = 1, bool saveJson = true, DateTimeOffset? retryDeadline = null)
            {
                for (int attempt = 1; ; attempt++)
                {
                    T response;
                    try
                    {
                        response = await request();
                    }
                    catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
                    {
                        await SharedResponseHelper.SaveExceptionAsync(outputDirectory,
                            $"{++responseFileNumber:000}-{stage}-attempt-{attempt:000}-error.txt",
                            exception, cancellationToken);
                        if (attempt >= maximumAttempts || !IsTransient(exception) ||
                            (retryDeadline.HasValue && DateTimeOffset.UtcNow >= retryDeadline.Value))
                            throw;
                        await Task.Delay(pollingInterval, cancellationToken);
                        continue;
                    }

                    if (saveJson)
                        await SharedResponseHelper.SaveAsync(outputDirectory,
                            $"{++responseFileNumber:000}-{stage}.json", response, cancellationToken);
                    return response;
                }
            }

            static bool IsTransient(Exception exception) => exception is ParallelModelApiException apiException
                ? (int)apiException.StatusCode is 404 or 408 or 409 or 429 or >= 500
                : exception is System.Net.Http.HttpRequestException or TimeoutException or TaskCanceledException;
        }

        // No dataset compatibility mapping is needed: all declared requests are enabled.
        public static TheoryData<string, ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>> DatasetRequests => new()
        {
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.Fetch20Newsgroups),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.Fetch20Newsgroups,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            Subset = "train",
                            Remove = new List<string> { "headers", "footers", "quotes" },
                            NRetries = 1,
                            Delay = 1.0
                        },
                        AllowNetwork = true
                    },
                    RequestTimeoutSeconds = 1800,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-fetch_20newsgroups.zip",
                        Description = "scikit-learn datasets operation: fetch_20newsgroups",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "fetch_20newsgroups" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.Fetch20NewsgroupsVectorized),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.Fetch20NewsgroupsVectorized,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            Subset = "train",
                            Normalize = true,
                            NRetries = 1,
                            Delay = 1.0
                        },
                        AllowNetwork = true
                    },
                    RequestTimeoutSeconds = 1800,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-fetch_20newsgroups_vectorized.zip",
                        Description = "scikit-learn datasets operation: fetch_20newsgroups_vectorized",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "fetch_20newsgroups_vectorized" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.FetchCaliforniaHousing),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.FetchCaliforniaHousing,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NRetries = 1,
                            Delay = 1.0
                        },
                        AllowNetwork = true
                    },
                    RequestTimeoutSeconds = 1800,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-fetch_california_housing.zip",
                        Description = "scikit-learn datasets operation: fetch_california_housing",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "fetch_california_housing" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.FetchOpenml),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.FetchOpenml,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            DataId = 61,
                            NRetries = 1,
                            Delay = 1.0
                        },
                        AllowNetwork = true
                    },
                    RequestTimeoutSeconds = 1800,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-fetch_openml.zip",
                        Description = "scikit-learn datasets operation: fetch_openml",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "fetch_openml" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.LoadBreastCancer),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadBreastCancer,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams()
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-load_breast_cancer.zip",
                        Description = "scikit-learn datasets operation: load_breast_cancer",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "load_breast_cancer" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.LoadDiabetes),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadDiabetes,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            Scaled = true
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-load_diabetes.zip",
                        Description = "scikit-learn datasets operation: load_diabetes",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "load_diabetes" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.LoadIris),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadIris,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams()
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-load_iris.zip",
                        Description = "scikit-learn datasets operation: load_iris",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "load_iris" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.LoadLinnerud),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadLinnerud,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams()
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-load_linnerud.zip",
                        Description = "scikit-learn datasets operation: load_linnerud",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "load_linnerud" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.LoadWine),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.LoadWine,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams()
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-load_wine.zip",
                        Description = "scikit-learn datasets operation: load_wine",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "load_wine" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeBiclusters),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeBiclusters,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            Shape = new List<int> { 80, 24 },
                            NClusters = JsonSerializer.SerializeToElement(4),
                            Noise = 0.15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_biclusters.zip",
                        Description = "scikit-learn datasets operation: make_biclusters",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_biclusters" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeBlobs),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeBlobs,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 3,
                            Centers = 4,
                            ClusterStd = 1.2,
                            ReturnCenters = true,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_blobs.zip",
                        Description = "scikit-learn datasets operation: make_blobs",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_blobs" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeCheckerboard),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeCheckerboard,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            Shape = new List<int> { 90, 30 },
                            NClusters = JsonSerializer.SerializeToElement(new[] { 3, 4 }),
                            Noise = 0.15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_checkerboard.zip",
                        Description = "scikit-learn datasets operation: make_checkerboard",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_checkerboard" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeCircles),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeCircles,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.05,
                            Factor = 0.5,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_circles.zip",
                        Description = "scikit-learn datasets operation: make_circles",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_circles" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeClassification),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeClassification,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 12,
                            NInformative = 7,
                            NRedundant = 2,
                            NRepeated = 0,
                            NClasses = 3,
                            NClustersPerClass = 1,
                            FlipY = 0.01,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_classification.zip",
                        Description = "scikit-learn datasets operation: make_classification",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_classification" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman1),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman1,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 10,
                            Noise = 0.15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_friedman1.zip",
                        Description = "scikit-learn datasets operation: make_friedman1",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_friedman1" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman2),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman2,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_friedman2.zip",
                        Description = "scikit-learn datasets operation: make_friedman2",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_friedman2" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman3),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeFriedman3,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_friedman3.zip",
                        Description = "scikit-learn datasets operation: make_friedman3",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_friedman3" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeGaussianQuantiles),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeGaussianQuantiles,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 3,
                            NClasses = 3,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_gaussian_quantiles.zip",
                        Description = "scikit-learn datasets operation: make_gaussian_quantiles",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_gaussian_quantiles" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeHastie102),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeHastie102,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_hastie_10_2.zip",
                        Description = "scikit-learn datasets operation: make_hastie_10_2",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_hastie_10_2" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeLowRankMatrix),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeLowRankMatrix,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 180,
                            NFeatures = 12,
                            EffectiveRank = 5,
                            TailStrength = 0.1,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_low_rank_matrix.zip",
                        Description = "scikit-learn datasets operation: make_low_rank_matrix",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_low_rank_matrix" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeMoons),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeMoons,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.08,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_moons.zip",
                        Description = "scikit-learn datasets operation: make_moons",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_moons" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeMultilabelClassification),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeMultilabelClassification,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 15,
                            NClasses = 4,
                            NLabels = 2,
                            AllowUnlabeled = false,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_multilabel_classification.zip",
                        Description = "scikit-learn datasets operation: make_multilabel_classification",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_multilabel_classification" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeRegression),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeRegression,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 10,
                            NInformative = 6,
                            NTargets = 1,
                            Noise = 4.0,
                            Coef = true,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_regression.zip",
                        Description = "scikit-learn datasets operation: make_regression",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_regression" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSCurve),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSCurve,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.05,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_s_curve.zip",
                        Description = "scikit-learn datasets operation: make_s_curve",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_s_curve" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseCodedSignal),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseCodedSignal,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 120,
                            NFeatures = 15,
                            NComponents = 25,
                            NNonzeroCoefs = 4,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_sparse_coded_signal.zip",
                        Description = "scikit-learn datasets operation: make_sparse_coded_signal",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_sparse_coded_signal" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseSpdMatrix),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseSpdMatrix,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NDim = 30,
                            Alpha = 0.95,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_sparse_spd_matrix.zip",
                        Description = "scikit-learn datasets operation: make_sparse_spd_matrix",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_sparse_spd_matrix" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseUncorrelated),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSparseUncorrelated,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            NFeatures = 10,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_sparse_uncorrelated.zip",
                        Description = "scikit-learn datasets operation: make_sparse_uncorrelated",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_sparse_uncorrelated" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSpdMatrix),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSpdMatrix,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NDim = 15,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_spd_matrix.zip",
                        Description = "scikit-learn datasets operation: make_spd_matrix",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_spd_matrix" }
                    }
                }
            },
            {
                nameof(DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSwissRoll),
                new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>
                {
                    Input = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.InputModel
                    {
                        AlgorithmType = DatasetPredefinedValues.DatasetAlgorithmTypes.MakeSwissRoll,
                        PackageType = DatasetPredefinedValues.DatasetPackageTypes.ScikitLearn,
                        AlgorithmParams = new ScikitLearnDatasetAlgorithmParams
                        {
                            NSamples = 240,
                            Noise = 0.05,
                            RandomState = 42
                        }
                    },
                    RequestTimeoutSeconds = 300,
                    Output = new ParallelModelDatasetSendRequestModel<ScikitLearnDatasetAlgorithmParams>.OutputModel
                    {
                        Name = "datasets-make_swiss_roll.zip",
                        Description = "scikit-learn datasets operation: make_swiss_roll",
                        RecordType = DatasetPredefinedValues.DatasetRecordTypes.Generic,
                        AccessTier = DatasetPredefinedValues.DatasetAccessTiers.Hot,
                        Tags = new List<string> { "datasets", "make_swiss_roll" }
                    }
                }
            }
        };
    }
}