using ParallelModel.Sdk.Internal;

namespace ParallelModel.Sdk.UnitTests;

public sealed class MimeTypeHelperTests
{
    [Theory]
    [InlineData("photo.png", "image/png")]
    [InlineData("photo.jpg", "image/jpeg")]
    [InlineData("photo.jpeg", "image/jpeg")]
    [InlineData("anim.gif", "image/gif")]
    [InlineData("photo.webp", "image/webp")]
    [InlineData("image.svg", "image/svg+xml")]
    [InlineData("table.csv", "text/csv; charset=utf-8")]
    [InlineData("table.tsv", "text/tab-separated-values; charset=utf-8")]
    [InlineData("table.txv", "text/tab-separated-values; charset=utf-8")]
    [InlineData("file.txt", "text/plain; charset=utf-8")]
    [InlineData("file.log", "text/plain; charset=utf-8")]
    [InlineData("data.json", "application/json")]
    [InlineData("data.jsonl", "application/x-ndjson")]
    [InlineData("paper.pdf", "application/pdf")]
    [InlineData("archive.zip", "application/zip")]
    [InlineData("model.joblib", "application/octet-stream")]
    [InlineData("model.job", "application/octet-stream")]
    [InlineData("model.pkl", "application/octet-stream")]
    [InlineData("model.pickle", "application/octet-stream")]
    [InlineData("arr.npy", "application/octet-stream")]
    [InlineData("arr.npz", "application/octet-stream")]
    [InlineData("table.parquet", "application/vnd.apache.parquet")]
    [InlineData("config.yaml", "application/yaml")]
    [InlineData("config.yml", "application/yaml")]
    [InlineData("README.md", "text/markdown; charset=utf-8")]
    public void GuessMimeType_KnownExtension_ReturnsExpectedType(string path, string expected)
    {
        Assert.Equal(expected, MimeTypeHelper.GuessMimeType(path));
    }

    [Theory]
    [InlineData("photo.PNG", "image/png")]
    [InlineData("DATA.CSV", "text/csv; charset=utf-8")]
    [InlineData("My.Report.PDF", "application/pdf")]
    public void GuessMimeType_ExtensionIsCaseInsensitive(string path, string expected)
    {
        Assert.Equal(expected, MimeTypeHelper.GuessMimeType(path));
    }

    [Theory]
    [InlineData("unknown.xyz")]
    [InlineData("filename")]
    [InlineData("archive.tar.gz")]
    public void GuessMimeType_UnknownExtension_ReturnsOctetStream(string path)
    {
        Assert.Equal("application/octet-stream", MimeTypeHelper.GuessMimeType(path));
    }

    [Fact]
    public void GuessMimeType_UsesLastFileExtension()
    {
        Assert.Equal("application/json", MimeTypeHelper.GuessMimeType("reports/data.backup.json"));
    }
}
