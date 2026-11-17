
using DotNetEnv;

namespace ParallelModel.Sdk.UnitTests.Helpers
{
    public static class TestEnvironmentHelper
    {
        public static string Required(string name)
        {
            string? value = Environment.GetEnvironmentVariable(name);
            return !string.IsNullOrWhiteSpace(value)
                ? value
                : throw new InvalidOperationException(
                    $"Environment variable '{name}' is missing or empty.");
        }

        public static Guid RequiredGuid(string name)
        {
            return Guid.TryParse(Required(name), out Guid value) &&
                   value != Guid.Empty
                ? value
                : throw new InvalidOperationException(
                    $"Environment variable '{name}' must be a non-empty GUID.");
        }

        public static void LoadEnvIfAvailable()
        {
            string[] startDirectories =
            {
                Directory.GetCurrentDirectory(),
                AppContext.BaseDirectory
            };
            foreach (string startDirectory in startDirectories)
            {
                DirectoryInfo? directory = new DirectoryInfo(startDirectory);
                while (directory is not null)
                {
                    string path = Path.Combine(directory.FullName, ".env");
                    if (File.Exists(path))
                    {
                        Env.Load(path);
                        Console.WriteLine($"Loaded .env from: {path}");
                        return;
                    }
                    directory = directory.Parent;
                }
            }
            throw new FileNotFoundException(
                "Could not find .env in the current directory or any parent directory.");
        }
    }
}