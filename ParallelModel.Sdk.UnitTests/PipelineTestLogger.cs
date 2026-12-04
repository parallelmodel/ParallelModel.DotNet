namespace ParallelModel.Sdk.UnitTests;

internal sealed class PipelineTestLogger
{
    private readonly Xunit.ITestOutputHelper testOutputHelper;
    private readonly System.Text.StringBuilder stringBuilder = new System.Text.StringBuilder();
    private readonly string logFileName;

    public PipelineTestLogger(Xunit.ITestOutputHelper testOutputHelper, string logFileName)
    {
        this.testOutputHelper = testOutputHelper;
        this.logFileName = logFileName;
    }

    public void WriteLine(string message)
    {
        lock (stringBuilder)
        {
            stringBuilder.AppendLine(message);
            testOutputHelper.WriteLine(message);
        }
    }

    public void Save()
    {
        string logDirectoryPath = System.IO.Path.Combine(
            System.AppContext.BaseDirectory, "outputs", "pipeline");
        System.IO.Directory.CreateDirectory(logDirectoryPath);
        string logFilePath = System.IO.Path.Combine(logDirectoryPath, logFileName);
        lock (stringBuilder)
        {
            System.IO.File.WriteAllText(logFilePath, stringBuilder.ToString());
        }
        testOutputHelper.WriteLine($"Pipeline log saved: {logFilePath}");
    }
}
