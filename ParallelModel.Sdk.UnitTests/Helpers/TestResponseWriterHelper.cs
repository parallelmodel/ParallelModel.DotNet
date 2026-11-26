using System.Text.Json;

namespace ParallelModel.Sdk.UnitTests.Helpers;

internal static class TestResponseWriterHelper
{
    public const string Authentication = "authentication";
    public const string Dataset = "dataset";
    public const string Blob = "blob";
    public const string ModelSelection = "model-selection";
    public const string Impute = "impute";
    public const string Preprocessing = "preprocessing";
    public const string FeatureExtraction = "feature-extraction";
    public const string FeatureSelection = "feature-selection";
    public const string TrainingReady = "training-ready";
    public const string PipelineReady = "pipeline-ready";
    public const string NeuralNetworkReady = "neural-network-ready";
    public const string Svm = "svm";
    public const string Tree = "tree";
    public const string NeuralNetwork = "neural-network";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static string OutputDirectory => GetOutputDirectory(Authentication);

    public static string GetOutputDirectory(string category)
    {
        string folder = category switch
        {
            Authentication => Authentication,
            Blob => Blob,
            Dataset => Dataset,
            ModelSelection => ModelSelection,
            Impute => Impute,
            Preprocessing => Preprocessing,
            FeatureExtraction => FeatureExtraction,
            FeatureSelection => FeatureSelection,
            TrainingReady => TrainingReady,
            PipelineReady => PipelineReady,
            NeuralNetworkReady => NeuralNetworkReady,
            NeuralNetwork => NeuralNetwork,
            Svm => Svm,
            Tree => Tree,
            _ => throw new ArgumentOutOfRangeException(nameof(category),
                "Category must be 'authentication', 'blob', 'dataset', 'model-selection', 'impute', 'preprocessing', 'feature-extraction', 'feature-selection', 'training-ready', 'pipeline-ready', or 'neural-network-ready', 'neural-network', or 'svm'.")
        };
        return Path.Combine(GetOutputRoot(), folder);
    }

    public static string Save(string testName, object response) =>
        Save(Authentication, testName, response);

    public static string Save(string category, string testName, object response, string? source = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(testName);
        ArgumentNullException.ThrowIfNull(response);
        string outputDirectory = GetOutputDirectory(category);
        string safeName = new string(testName.Select(c =>
            char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.' ? c : '_').ToArray());
        string filePath = Path.Combine(outputDirectory, $"{safeName}-response.json");
        Directory.CreateDirectory(outputDirectory);
        string tempPath = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            object payload = source is null
                ? response
                : new
                {
                    test = testName,
                    source,
                    response
                };
            File.WriteAllText(tempPath, JsonSerializer.Serialize(payload, JsonOptions));
            File.Move(tempPath, filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }

        return filePath;
    }

    public static string SaveException(
        string category,
        string testName,
        Exception exception,
        string? scenario = null,
        string source = "offline-test")
    {
        ArgumentNullException.ThrowIfNull(exception);
        string outputName = scenario is null ? testName : $"{testName}_{scenario}";
        return Save(category, outputName, new
        {
            error = new
            {
                type = exception.GetType().FullName,
                message = exception.Message
            }
        }, source);
    }

    private static string GetTestProjectDirectory()
    {
        DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.EnumerateFiles(directory.FullName, "*.csproj")
                .Any(project => Path.GetFileNameWithoutExtension(project)
                    .Contains("Test", StringComparison.OrdinalIgnoreCase)))
                return directory.FullName;
            directory = directory.Parent;
        }
        return Directory.GetCurrentDirectory();
    }

    internal sealed class RunLog
    {
        private readonly string Category;
        internal RunLog(string category) => Category = category;
        private int _number;
        private readonly string _prefix = $"TR-{DateTimeOffset.UtcNow:MMddHHmm}-{Guid.NewGuid().ToString("N")[..8]}";

        public string Next(string stage) => $"{_prefix}-{Interlocked.Increment(ref _number):000}-{stage}";

        public void Save(string stage, object payload) =>
            TestResponseWriterHelper.Save(Category, Next(stage), payload, source: "live-workflow");

        public void Error(string stage, Exception error) =>
            TestResponseWriterHelper.SaveException(Category, Next(stage), error, source: "live-api");

        public string SaveCsv(string stage, byte[] bytes)
        {
            Assert.NotEmpty(bytes);
            string dir = Path.Combine(TestResponseWriterHelper.GetOutputDirectory(Category), "artifacts");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, Next(stage) + ".csv");
            File.WriteAllBytes(path, bytes);
            Save(stage + "-saved-file", new
            {
                path,
                size_bytes = bytes.Length
            });
            return path;
        }
        public async Task<string> SaveArtifactAsync(string stage, string filename, byte[] bytes,
            CancellationToken token)
        {
            Assert.NotEmpty(bytes);
            string dir = Path.Combine(GetOutputDirectory(Category), "artifacts");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, Next(stage) + "-" + Path.GetFileName(filename));
            await File.WriteAllBytesAsync(path, bytes, token);
            return path;
        }
    }
    internal static string GetOutputRoot() => Environment.GetEnvironmentVariable("PARALLELMODEL_TEST_OUTPUT_ROOT")
        ?? Path.Combine(GetTestProjectDirectory(), "output");

    private static readonly JsonSerializerOptions ScopedJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    internal sealed class ScopedRunLog
    {
        public string DirectoryPath
        {
            get;
        }
        private int _number;
        private readonly string _prefix = Guid.NewGuid().ToString("N")[..8];
        private readonly CancellationToken _cancellationToken;
        internal ScopedRunLog(string category, string scenario, string algorithm, CancellationToken cancellationToken)
        {
            ValidatePathSegment(scenario);
            ValidatePathSegment(algorithm);
            DirectoryPath = Path.Combine(GetOutputDirectory(category), scenario, algorithm);
            _cancellationToken = cancellationToken;
        }
        internal async Task SaveAsync(string stage, object response) =>
            await SaveResponseAsync(DirectoryPath, $"{_prefix}-{Interlocked.Increment(ref _number):D3}-{stage}", response,
                ScopedJsonOptions, _cancellationToken);
        internal Task ErrorAsync(Exception exception) => SaveAsync("error", new
        {
            type = exception.GetType().FullName,
            exception.Message,
            exception.StackTrace
        });
        internal Task<string> SaveArtifactAsync(string path, byte[] bytes) =>
            TestResponseWriterHelper.SaveArtifactAsync(DirectoryPath, path, bytes, _cancellationToken);
    }
    internal static async Task<string> SaveResponseAsync(
        string outputDirectory, string testName, object response,
        JsonSerializerOptions? jsonSerializerOptions = null,
        CancellationToken cancellationToken = default)
    {
        ValidatePathSegment(testName);
        ArgumentNullException.ThrowIfNull(response);
        string filePath = Path.Combine(outputDirectory, $"{testName}.json");
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(response, jsonSerializerOptions ?? JsonOptions);
        await WriteFileAsync(filePath, bytes, cancellationToken);
        return filePath;
    }

    internal static async Task<string> SaveArtifactAsync(
        string outputDirectory, string artifactPath, byte[] bytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        Assert.NotEmpty(bytes);
        string filePath = Path.Combine(outputDirectory, "artifacts");
        foreach (string segment in artifactPath.Replace('\\', '/').Split('/'))
        {
            ValidatePathSegment(segment);
            filePath = Path.Combine(filePath, segment);
        }
        await WriteFileAsync(filePath, bytes, cancellationToken);
        Assert.Equal((long)bytes.Length, new FileInfo(filePath).Length);
        return filePath;
    }

    private static void ValidatePathSegment(string segment)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(segment);
        if (segment is "." or ".." || segment.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            segment.IndexOfAny(new char[] { '/', '\\', ':' }) >= 0 || segment.EndsWith('.') || segment.EndsWith(' '))
            throw new ArgumentException($"Invalid output path segment '{segment}'.", nameof(segment));
    }

    internal static async Task WriteFileAsync(string filePath, byte[] bytes, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        string temporaryPath = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temporaryPath, bytes, cancellationToken);
            File.Move(temporaryPath, filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

}
