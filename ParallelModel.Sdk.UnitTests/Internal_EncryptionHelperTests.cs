using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.Internal;

namespace ParallelModel.Sdk.UnitTests;

public sealed class EncryptionHelperTests
{
    private static readonly string ValidKey = Convert.ToBase64String(Enumerable.Range(0, 32)
        .Select(x => (byte)x).ToArray());

    [Fact]
    public void CreateHeaders_ValidKey_UsesExpectedDefaultHeader()
    {
        var headers = EncryptionHelper.CreateHeaders(ValidKey);

        Assert.Single(headers);
        Assert.Equal(ValidKey, headers["X-ParallelModel-Encryption-Key-Input1"]);
    }

    [Fact]
    public void CreateHeaders_CustomHeaderName_UsesCustomName()
    {
        var headers = EncryptionHelper.CreateHeaders(ValidKey, "X-Custom-Key");

        Assert.Single(headers);
        Assert.Equal(ValidKey, headers["X-Custom-Key"]);
        Assert.False(headers.ContainsKey(EncryptionHelper.Input1Header));
    }

    [Fact]
    public void CreateHeaders_OuterWhitespace_TrimsBase64String()
    {
        var headers = EncryptionHelper.CreateHeaders($"  {ValidKey}\t");

        Assert.Equal(ValidKey, headers[EncryptionHelper.Input1Header]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t\r\n")]
    public void CreateHeaders_NullOrWhitespace_Throws(string? key)
    {
        var ex = Assert.Throws<ParallelModelConfigurationException>(
            () => EncryptionHelper.CreateHeaders(key!));

        Assert.Contains("AES-256", ex.Message);
    }

    [Theory]
    [InlineData("not-base64")]
    [InlineData("%%%")]
    [InlineData("abc")]
    public void CreateHeaders_InvalidBase64_Throws(string key)
    {
        var ex = Assert.Throws<ParallelModelConfigurationException>(
            () => EncryptionHelper.CreateHeaders(key));

        Assert.Contains("Base64", ex.Message);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(24)]
    [InlineData(31)]
    [InlineData(33)]
    [InlineData(64)]
    public void CreateHeaders_IncorrectDecodedLength_Throws(int length)
    {
        var key = Convert.ToBase64String(new byte[length]);

        var ex = Assert.Throws<ParallelModelConfigurationException>(
            () => EncryptionHelper.CreateHeaders(key));

        Assert.Contains("32 bytes", ex.Message);
    }

    [Fact]
    public void CreateHeaders_InternalWhitespace_Throws()
    {
        var key = ValidKey.Insert(10, " \n");

        var ex = Assert.Throws<ParallelModelConfigurationException>(
            () => EncryptionHelper.CreateHeaders(key));

        Assert.Contains("internal whitespace", ex.Message);
    }

    [Fact]
    public void CreateHeaders_SeparateCalls_ReturnSeparateDictionaries()
    {
        var first = EncryptionHelper.CreateHeaders(ValidKey);
        var second = EncryptionHelper.CreateHeaders(ValidKey);

        Assert.NotSame(first, second);
        first[EncryptionHelper.Input1Header] = "changed";
        Assert.Equal(ValidKey, second[EncryptionHelper.Input1Header]);
    }
}
