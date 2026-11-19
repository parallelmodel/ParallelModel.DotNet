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
            _ => throw new ArgumentOutOfRangeException(nameof(category),
                "Category must be 'authentication', 'blob', 'dataset', 'model-selection', 'impute', 'preprocessing', 'feature-extraction', or 'feature-selection'.")
        };
        return Path.Combine(GetTestProjectDirectory(), "output", folder);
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
}