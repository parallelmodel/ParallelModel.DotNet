namespace ParallelModel.Sdk.UnitTests.Helpers
{
    public static class SharedArtifactHelper
    {
        public static async Task<string> SaveAsync(string outputDirectory, int artifactIndex,
            string artifactPath, byte[] bytes, CancellationToken cancellationToken = default)
        {
            string artifactDirectory = Path.Combine(outputDirectory, "artifacts");
            Directory.CreateDirectory(artifactDirectory);

            // Use only the file name; the index prevents collisions between artifact paths.
            string originalFileName = Path.GetFileName(artifactPath.Replace('\\', '/'));
            char[] invalidCharacters = Path.GetInvalidFileNameChars();
            string safeFileName = new(originalFileName.Select(character =>
                invalidCharacters.Contains(character) || "<>:\"/\\|?*".Contains(character)
                    ? '_' : character).ToArray());
            safeFileName = safeFileName.TrimEnd(' ', '.');
            if (string.IsNullOrEmpty(safeFileName))
                safeFileName = "artifact.bin";

            string filePath = Path.Combine(artifactDirectory, $"{artifactIndex:000}-{safeFileName}");
            await File.WriteAllBytesAsync(filePath, bytes, cancellationToken);
            return filePath;
        }
    }
}