using ParallelModel.Sdk.Authentication;
using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.Shared.Model.Models;
using ParallelModel.Sdk.UnitTests.Helpers;

namespace ParallelModel.Sdk.UnitTests
{
    [Collection("Model")]
    public sealed class Model
    {
        private static readonly SharedSendThrottle sendThrottle = new(TimeSpan.FromSeconds(12));

        [Theory]
        [MemberData(nameof(ModelRequests))]
        public async Task Run(
            ModelType modelType,
            ModelEnvironment modelEnvironment,
            ModelAccessType modelAccessType)
        {
            // 1. Initialise the client and output paths.
            SharedEnvironmentHelper.LoadEnvIfAvailable();
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            TimeSpan apiRequestTimeout = TimeSpan.FromSeconds(300);

            ParallelModelClient parallelModelClient = new(new DefaultParallelModelAuthenticationOptions
            {
                Region = SharedEnvironmentHelper.Required("PARALLELMODEL_REGION"),
                ClientId = SharedEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
                ClientSecret = SharedEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
                Timeout = TimeSpan.FromSeconds(90)
            });

            string runId = Guid.NewGuid().ToString("N");
            string outputDirectory = Path.Combine(
                SharedEnvironmentHelper.OutputDirectory, "models",
                modelType.ToString(), modelEnvironment.ToString(), runId);
            Directory.CreateDirectory(outputDirectory);
            int responseFileNumber = 0;

            // 2. Create a new model with a unique name for this invocation.
            ParallelModelCreateRequestModel parallelModelCreateRequestModel =
                new ParallelModelCreateRequestModel
                {
                    Name = $"integration-{modelType}-{modelEnvironment}-{runId}",
                    Description = "ParallelModel SDK model integration test.",
                    ModelType = modelType,
                    Environment = modelEnvironment,
                    Status = ModelStatus.Enabled,
                    IsLive = false,
                    AccessTypes = modelAccessType
                };

            await sendThrottle.WaitForSendSlotAsync(cancellationToken);
            await SharedResponseHelper.SaveAsync(outputDirectory,
                $"{++responseFileNumber:000}-create-request.json",
                parallelModelCreateRequestModel, cancellationToken);

            ParallelModelModelResponseModel parallelModelModelResponseModel1 =
                await RequestAsync("create", () => parallelModelClient.ModelClient.CreateAsync(
                    request: parallelModelCreateRequestModel,
                    timeout: apiRequestTimeout,
                    cancellationToken: cancellationToken));

            Guid modelId = parallelModelModelResponseModel1.Id;

            // 3. Retrieve the newly created model.
            ParallelModelModelResponseModel parallelModelModelResponseModel2 =
                await RequestAsync("get", () => parallelModelClient.ModelClient.GetAsync(
                    modelId: modelId,
                    timeout: apiRequestTimeout,
                    cancellationToken: cancellationToken));

            // 4. Retrieve all non-deleted models.
            ParallelModelGetAllResponseModel parallelModelGetAllResponseModel1 =
                await RequestAsync("get-all", () => parallelModelClient.ModelClient.GetAllAsync(
                    includeDeleted: false,
                    timeout: apiRequestTimeout,
                    cancellationToken: cancellationToken));

            // 5. Soft-delete only the model created by this invocation.
            ParallelModelResponse parallelModelResponse =
                await RequestAsync("delete", () => parallelModelClient.ModelClient.DeleteAsync(
                    modelId: modelId,
                    timeout: apiRequestTimeout,
                    cancellationToken: cancellationToken));

            // 6. Retrieve models with and without deleted records.
            ParallelModelGetAllResponseModel parallelModelGetAllResponseModel2 =
                await RequestAsync("get-all-after-delete", () => parallelModelClient.ModelClient.GetAllAsync(
                    includeDeleted: false,
                    timeout: apiRequestTimeout,
                    cancellationToken: cancellationToken));

            ParallelModelGetAllResponseModel parallelModelGetAllResponseModel3 =
                await RequestAsync("get-all-include-deleted", () => parallelModelClient.ModelClient.GetAllAsync(
                    includeDeleted: true,
                    timeout: apiRequestTimeout,
                    cancellationToken: cancellationToken));

            // Keep request execution and response numbering local to Run.
            async Task<T> RequestAsync<T>(string stage, Func<Task<T>> request)
            {
                T response;
                try
                {
                    response = await request();
                }
                catch (ParallelModelApiException parallelModelApiException)
                {
                    throw new InvalidOperationException(
                        $"StatusCode: {parallelModelApiException.StatusCode}\n" +
                        $"ErrorCode: {parallelModelApiException.ErrorCode}\n" +
                        $"Detail: {parallelModelApiException.Detail}\n" +
                        $"TraceId: {parallelModelApiException.TraceId}\n" +
                        $"RequestId: {parallelModelApiException.RequestId}",
                        parallelModelApiException);
                }
                catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
                {
                    await SharedResponseHelper.SaveExceptionAsync(outputDirectory,
                        $"{++responseFileNumber:000}-{stage}-error.txt",
                        exception, cancellationToken);
                    throw;
                }

                await SharedResponseHelper.SaveAsync(outputDirectory,
                    $"{++responseFileNumber:000}-{stage}.json",
                    response, cancellationToken);
                return response;
            }
        }

        public static TheoryData<ModelType, ModelEnvironment, ModelAccessType> ModelRequests => new()
        {
            {
                ModelType.MachineLearning,
                ModelEnvironment.Development,
                ModelAccessType.DotNet | ModelAccessType.Python
            },
            {
                ModelType.ArtificialIntelligence,
                ModelEnvironment.Testing,
                ModelAccessType.DotNet | ModelAccessType.TypeScript
            }
        };
    }
}
