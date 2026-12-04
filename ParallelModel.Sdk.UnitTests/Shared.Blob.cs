//using ParallelModel.Sdk.Authentication;
//using System.Security.Cryptography;
//using System.Text;
//using System.Text.Json;

//namespace ParallelModel.Sdk.UnitTests
//{
//    public sealed class Blob
//    {
//        [Fact]
//        public async Task UploadAsync()
//        {
//            await WithTemporaryBlobAsync(nameof(UploadAsync),
//                context =>
//                {
//                    Assert.True(context.UploadResponse.Ok);
//                    Assert.NotEqual(Guid.Empty, context.BlobId);
//                    Save(nameof(UploadAsync), new
//                    {
//                        blob_id = context.BlobId,
//                        upload = context.UploadResponse,
//                        source_sha256 = Sha256(context.OriginalBytes)
//                    });
//                    return Task.CompletedTask;
//                });
//        }

//        [Fact]
//        public async Task DownloadBytesAsync()
//        {
//            await WithTemporaryBlobAsync(nameof(DownloadBytesAsync),
//                async context =>
//                {
//                    byte[] actual = await context.Blobs.DownloadBytesAsync(
//                        context.ModelId, context.BlobId, context.EncryptionKey);
//                    Assert.Equal(context.OriginalBytes, actual);
//                    Save(nameof(DownloadBytesAsync), new
//                    {
//                        blob_id = context.BlobId,
//                        bytes_received = actual.Length,
//                        expected_sha256 = Sha256(context.OriginalBytes),
//                        actual_sha256 = Sha256(actual),
//                        content_matched = true
//                    });
//                });
//        }

//        [Fact]
//        public async Task DownloadToFileAsync()
//        {
//            await WithTemporaryBlobAsync(nameof(DownloadToFileAsync),
//                async context =>
//                {
//                    string destination = Path.Combine(context.WorkDirectory, "downloaded.txt");
//                    string actualPath = await context.Blobs
//                        .DownloadToFileAsync(context.ModelId, context.BlobId, context.EncryptionKey, destination);
//                    byte[] actual = await File.ReadAllBytesAsync(actualPath);
//                    Assert.Equal(Path.GetFullPath(destination), actualPath);
//                    Assert.Equal(context.OriginalBytes, actual);
//                    Assert.Empty(Directory.GetFiles(context.WorkDirectory, ".parallelmodel-*.part"));
//                    Save(nameof(DownloadToFileAsync), new
//                    {
//                        blob_id = context.BlobId,
//                        bytes_received = actual.Length,
//                        expected_sha256 = Sha256(context.OriginalBytes),
//                        actual_sha256 = Sha256(actual),
//                        content_matched = true,
//                        temporary_files_remaining = 0
//                    });
//                });
//        }

//        [Fact]
//        public async Task UpdateAsync()
//        {
//            await WithTemporaryBlobAsync(nameof(UpdateAsync),
//                async context =>
//                {
//                    byte[] updatedBytes = Encoding.UTF8.GetBytes(
//                        $"ParallelModel SDK live update test {Guid.NewGuid():N}\nnew,value\n2,updated\n");
//                    string updatedFile = Path.Combine(context.WorkDirectory, "updated.txt");
//                    await File.WriteAllBytesAsync(updatedFile, updatedBytes);
//                    ParallelModelResponse update = await context.Blobs.UpdateAsync(
//                        context.ModelId,
//                        context.BlobId,
//                        updatedFile,
//                        context.EncryptionKey,
//                        name: "ParallelModel SDK live test (updated)",
//                        description: "Temporary SDK integration-test file",
//                        recordType: "Generic",
//                        accessTier: "Hot",
//                        tags: ["sdk-live-test"]);

//                    Save(nameof(UpdateAsync) + "_api_response", new
//                    {
//                        blob_id = context.BlobId,
//                        update = update
//                    });
//                    Assert.True(update.Ok);

//                    byte[] downloaded = await context.Blobs.DownloadBytesAsync(
//                        context.ModelId, context.BlobId, context.EncryptionKey);
//                    Assert.Equal(updatedBytes, downloaded);

//                    Save(nameof(UpdateAsync), new
//                    {
//                        blob_id = context.BlobId,
//                        update = update,
//                        expected_sha256 = Sha256(updatedBytes),
//                        actual_sha256 = Sha256(downloaded),
//                        content_matched = true
//                    });
//                });
//        }

//        [Fact]
//        public async Task DeleteAsync()
//        {
//            await WithTemporaryBlobAsync(nameof(DeleteAsync),
//                async context =>
//                {
//                    ParallelModelResponse deleted = await context.Blobs.DeleteAsync(
//                        context.ModelId, context.BlobId, context.EncryptionKey);
//                    Assert.True(deleted.Ok);
//                    context.DeletedByTest = true;
//                    Save(nameof(DeleteAsync), new
//                    {
//                        blob_id = context.BlobId,
//                        delete = deleted
//                    });
//                });
//        }

//        private static async Task WithTemporaryBlobAsync(
//            string testName, Func<LiveBlobContext, Task> test)
//        {
//            TestEnvironmentHelper.LoadEnvIfAvailable();
//            TemporaryDirectory temporaryDirectory = new TemporaryDirectory();
//            DefaultParallelModelAuthenticationOptions defaultParallelModelAuthenticationOptions = new DefaultParallelModelAuthenticationOptions
//            {
//                Region = TestEnvironmentHelper.Required("PARALLELMODEL_REGION"),
//                ClientId = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
//                ClientSecret = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
//                Timeout = TimeSpan.FromSeconds(90),
//                AutoRefreshToken = true,
//                RefreshBeforeExpiry = TimeSpan.FromMinutes(2),
//                RetryOnUnauthorized = true,
//                MaxRetries = 3
//            };
//            ParallelModelClient parallelModelClient = new ParallelModelClient(defaultParallelModelAuthenticationOptions);
//            ParallelModelBlobClient parallelModelBlobClient = new ParallelModelBlobClient(parallelModelClient);
//            Guid modelId = TestEnvironmentHelper.RequiredGuid("PARALLELMODEL_MODEL_ID");
//            string encryptionKey = TestEnvironmentHelper.Required("PARALLELMODEL_ENCRYPTION_KEY_1");
//            byte[] original = Encoding.UTF8.GetBytes(
//                $"ParallelModel SDK live test {Guid.NewGuid():N}\nid,value\n1,original\n");
//            string originalFile = Path.Combine(temporaryDirectory.Path, "original.txt");
//            await File.WriteAllBytesAsync(originalFile, original);
//            Guid? createdBlobId = null;
//            bool deletedByTest = false;
//            Exception? testFailure = null;
//            try
//            {
//                ParallelModelResponse parallelModelResponse = await parallelModelBlobClient.UploadAsync(
//                    modelId,
//                    originalFile,
//                    encryptionKey,
//                    name: $"sdk-live-test-{Guid.NewGuid():N}",
//                    description: "Temporary file created by ParallelModel SDK xUnit integration tests",
//                    recordType: "Generic",
//                    accessTier: "Hot",
//                    tags: ["sdk-live-test"]);
//                ParallelModelResponse<ParallelModelBlobResponseModel> parallelModelResponseTyped = parallelModelResponse.AsTyped<ParallelModelBlobResponseModel>();
//                Save(testName + "_setup_upload", parallelModelResponseTyped);
//                Assert.True(parallelModelResponseTyped.Ok);
//                createdBlobId = parallelModelResponseTyped.Data?.Id;
//                LiveBlobContext context = new LiveBlobContext(
//                    parallelModelBlobClient, modelId, createdBlobId.Value, encryptionKey,
//                    temporaryDirectory.Path, original, parallelModelResponseTyped);

//                try
//                {
//                    await test(context);
//                }
//                finally
//                {
//                    deletedByTest = context.DeletedByTest;
//                }
//            }
//            catch (Exception exception)
//            {
//                testFailure = exception;
//                Save(testName + "_failure", new
//                {
//                    error_type = exception.GetType().FullName,
//                    uploaded_blob_id = createdBlobId,
//                    cleanup_will_be_attempted = createdBlobId.HasValue && !deletedByTest
//                });
//                throw;
//            }
//            finally
//            {
//                if (createdBlobId.HasValue && !deletedByTest)
//                {
//                    try
//                    {
//                        ParallelModelResponse cleanup = await parallelModelBlobClient.DeleteAsync(
//                            modelId, createdBlobId.Value, encryptionKey);
//                        Save(testName + "_cleanup", new
//                        {
//                            blob_id = createdBlobId.Value,
//                            delete = cleanup
//                        });
//                    }
//                    catch (Exception cleanupError)
//                    {
//                        Save(testName + "_cleanup_failed", new
//                        {
//                            blob_id = createdBlobId.Value,
//                            error_type = cleanupError.GetType().FullName,
//                            manual_cleanup_may_be_required = true
//                        });
//                        if (testFailure is null)
//                            throw;
//                    }
//                }
//            }
//        }

//        private static bool TryFindBlobId(JsonElement element, out Guid blobId)
//        {
//            blobId = Guid.Empty;
//            if (element.ValueKind != JsonValueKind.Object)
//                return false;

//            foreach (string field in new[] { "blob_id", "blobId", "BlobId", "blobID", "blob_uuid" })
//            {
//                if (element.TryGetProperty(field, out JsonElement candidate) &&
//                    candidate.ValueKind == JsonValueKind.String &&
//                    Guid.TryParse(candidate.GetString(), out blobId) &&
//                    blobId != Guid.Empty)
//                    return true;
//            }

//            // Top-level 'id' and 'blob.id' are also common blob creation responses.
//            foreach (string field in new[] { "id", "Id" })
//            {
//                if (element.TryGetProperty(field, out JsonElement candidate) &&
//                    candidate.ValueKind == JsonValueKind.String &&
//                    Guid.TryParse(candidate.GetString(), out blobId) &&
//                    blobId != Guid.Empty)
//                    return true;
//            }

//            foreach (string wrapper in new[] { "blob", "Blob", "result", "Result", "data", "Data" })
//            {
//                if (element.TryGetProperty(wrapper, out JsonElement nested) &&
//                    TryFindBlobId(nested, out blobId))
//                    return true;
//            }
//            return false;
//        }



//        private static string Sha256(byte[] contents) =>
//            Convert.ToHexString(SHA256.HashData(contents)).ToLowerInvariant();

//        private static void Save(string name, object response) =>
//            TestResponseWriterHelper.Save(TestResponseWriterHelper.Blob, name, response, source: "live-api");

//        private sealed class LiveBlobContext(
//            ParallelModelBlobClient blobs,
//            Guid modelId,
//            Guid blobId,
//            string encryptionKey,
//            string workDirectory,
//            byte[] originalBytes,
//            ParallelModelResponse<ParallelModelBlobResponseModel> uploadResponse)
//        {
//            public ParallelModelBlobClient Blobs { get; } = blobs;
//            public Guid ModelId { get; } = modelId;
//            public Guid BlobId { get; } = blobId;
//            public string EncryptionKey { get; } = encryptionKey;
//            public string WorkDirectory { get; } = workDirectory;
//            public byte[] OriginalBytes { get; } = originalBytes;
//            public ParallelModelResponse<ParallelModelBlobResponseModel> UploadResponse { get; } = uploadResponse;
//            public bool DeletedByTest
//            {
//                get; set;
//            }
//        }

//        private sealed class TemporaryDirectory : IDisposable
//        {
//            public string Path
//            {
//                get;
//            } = System.IO.Path.Combine(
//                System.IO.Path.GetTempPath(), $"pm-sdk-live-{Guid.NewGuid():N}");

//            public TemporaryDirectory() => Directory.CreateDirectory(Path);

//            public void Dispose()
//            {
//                const int maxAttempts = 6;
//                const int retryDelayMilliseconds = 250;
//                Exception? lastError = null;

//                for (int attempt = 1; attempt <= maxAttempts; attempt++)
//                {
//                    if (!Directory.Exists(Path))
//                        return;

//                    try
//                    {
//                        Directory.Delete(Path, recursive: true);
//                        return;
//                    }
//                    catch (IOException exception)
//                    {
//                        lastError = exception;
//                    }
//                    catch (UnauthorizedAccessException exception)
//                    {
//                        lastError = exception;
//                    }

//                    if (attempt < maxAttempts)
//                        System.Threading.Thread.Sleep(retryDelayMilliseconds);
//                }

//                throw new IOException(
//                    $"Unable to delete SDK live-test directory '{Path}' after {maxAttempts} attempts. " +
//                    "Check that UploadAsync disposes its input FileStream and multipart HTTP content.",
//                    lastError);
//            }
//        }
//    }
//}