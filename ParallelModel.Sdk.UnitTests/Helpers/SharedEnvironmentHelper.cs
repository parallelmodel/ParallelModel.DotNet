namespace ParallelModel.Sdk.UnitTests.Helpers
{
    public static class SharedEnvironmentHelper
    {
        private static readonly object LoadLock = new();

        public static string OutputDirectory
        {
            get;
        } =
            @"C:\GitHub\parallelmodel\ParallelModel.DotNet\ParallelModel.Sdk.UnitTests\outputs";

        public static string CacheDirectory => Path.Combine(OutputDirectory, "cache");

        // Load the nearest .env file without overwriting existing environment variables.
        // Search the test output directory first, then the current working directory.
        public static void LoadEnvIfAvailable(string? filePath = null)
        {
            lock (LoadLock)
            {
                string? environmentFilePath = filePath is null
                    ? FindEnvFile(AppContext.BaseDirectory)
                        ?? FindEnvFile(Directory.GetCurrentDirectory())
                    : Path.GetFullPath(filePath);

                if (environmentFilePath is null || !File.Exists(environmentFilePath))
                    return;

                Dictionary<string, string> variables = new(StringComparer.Ordinal);
                foreach (string fileLine in File.ReadLines(environmentFilePath))
                {
                    string line = fileLine.Trim();
                    if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                        continue;

                    if (line.StartsWith("export ", StringComparison.Ordinal))
                        line = line.Substring(7).TrimStart();

                    int separatorIndex = line.IndexOf('=');
                    if (separatorIndex <= 0)
                        continue;

                    string name = line.Substring(0, separatorIndex).Trim();
                    if (name.Length == 0)
                        continue;

                    string value = line.Substring(separatorIndex + 1).Trim();
                    variables[name] = ParseValue(value);
                }

                foreach (KeyValuePair<string, string> variable in variables)
                {
                    if (Environment.GetEnvironmentVariable(variable.Key) is null)
                        Environment.SetEnvironmentVariable(variable.Key, variable.Value);
                }
            }
        }

        public static string Required(string name)
        {
            string? value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"Required environment variable '{name}' is missing or empty.");

            return value;
        }

        public static Guid RequiredGuid(string name)
        {
            string value = Required(name);
            if (!Guid.TryParse(value, out Guid identifier))
                throw new FormatException($"Environment variable '{name}' must contain a valid GUID.");

            return identifier;
        }

        private static string? FindEnvFile(string startDirectory)
        {
            DirectoryInfo? directory = new(startDirectory);
            while (directory is not null)
            {
                string candidatePath = Path.Combine(directory.FullName, ".env");
                if (File.Exists(candidatePath))
                    return candidatePath;

                directory = directory.Parent;
            }

            return null;
        }

        private static string ParseValue(string value)
        {
            // Preserve literal hashes and spaces inside single or double quotes.
            if (value.Length >= 2 && (value[0] == '\'' || value[0] == '"'))
            {
                char quote = value[0];
                int closingQuoteIndex = value.LastIndexOf(quote);
                if (closingQuoteIndex > 0)
                {
                    string suffix = value.Substring(closingQuoteIndex + 1).Trim();
                    if (suffix.Length == 0 || suffix.StartsWith("#", StringComparison.Ordinal))
                        return value.Substring(1, closingQuoteIndex - 1);
                }
            }

            // An unquoted hash is a comment only at the start or after whitespace.
            for (int index = 0; index < value.Length; index++)
            {
                if (value[index] == '#' && (index == 0 || char.IsWhiteSpace(value[index - 1])))
                    return value.Substring(0, index).TrimEnd();
            }

            return value;
        }
    }
}