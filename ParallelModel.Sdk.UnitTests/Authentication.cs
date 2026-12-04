//using ParallelModel.Sdk.Authentication;
//using ParallelModel.Sdk.Authentication.Models.Authentication;
//using ParallelModel.Sdk.Exceptions;
//using ParallelModel.Sdk.UnitTests.Helpers;

//namespace ParallelModel.Sdk.UnitTests
//{
//    public sealed class Authentication
//    {
//        [Fact]
//        [Trait("Category", "Integration")]
//        public async Task Live_GetScopesAndAuthenticate_StoresRedactedResponse()
//        {
//            TestEnvironmentHelper.LoadEnvIfAvailable();
//            DefaultParallelModelAuthenticationOptions options = new DefaultParallelModelAuthenticationOptions
//            {
//                Region = TestEnvironmentHelper.Required("PARALLELMODEL_REGION"),
//                ClientId = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_ID"),
//                ClientSecret = TestEnvironmentHelper.Required("PARALLELMODEL_CLIENT_SECRET"),
//                AutoRefreshToken = true,
//                RefreshBeforeExpiry = TimeSpan.FromMinutes(2),
//                RetryOnUnauthorized = true,
//                MaxRetries = 3
//            };
//            using HttpClient client = new HttpClient();
//            DefaultParallelModelAuthentication authentication = new DefaultParallelModelAuthentication(
//                options, client, TimeProvider.System);
//            IReadOnlyList<ScopeModel> scopes = await authentication.GetScopesAsync(TestContext.Current.CancellationToken);
//            try
//            {
//                string token = await authentication.RefreshAsync(TestContext.Current.CancellationToken);
//                Assert.NotEmpty(scopes);
//                Assert.False(string.IsNullOrWhiteSpace(token));
//                Assert.Equal(token, await authentication.GetTokenAsync(TestContext.Current.CancellationToken));
//                Assert.False(string.IsNullOrWhiteSpace(token));
//                TestResponseWriterHelper.Save(TestResponseWriterHelper.Authentication, nameof(Live_GetScopesAndAuthenticate_StoresRedactedResponse), new
//                {
//                    source = "live",
//                    region = options.Region,
//                    scopes_response = scopes,
//                    authentication_response = new
//                    {
//                        access_token = "[REDACTED]",
//                        authenticated = !string.IsNullOrWhiteSpace(token),
//                        token_length = token.Length
//                    }
//                });
//            }
//            catch (ParallelModelAuthenticationException ex)
//            {
//                Console.WriteLine($"HTTP Status: {(int)ex.StatusCode}");
//                Console.WriteLine($"Error Code: {ex.ErrorCode}");
//                Console.WriteLine($"Detail: {ex.Detail}");
//                Console.WriteLine($"Trace ID: {ex.TraceId}");
//                Console.WriteLine($"Request ID: {ex.RequestId}");
//                foreach (var error in ex.ValidationErrors)
//                {
//                    Console.WriteLine(
//                        $"{error.Key}: {string.Join(", ", error.Value)}");
//                }
//                throw;
//            }
//        }
//    }
//}