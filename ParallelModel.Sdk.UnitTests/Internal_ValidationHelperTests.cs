using ParallelModel.Sdk.Exceptions;
using ParallelModel.Sdk.Internal;

namespace ParallelModel.Sdk.UnitTests;

public sealed class ValidationHelperTests
{
    [Theory]
    [InlineData("value", "value")]
    [InlineData("  value  ", "value")]
    [InlineData("\tvalue\n", "value")]
    public void Required_WithValidString_ReturnsTrimmedString(string value, string expected)
    {
        Assert.Equal(expected, ValidationHelper.Required(value, "parameter"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Required_WithNullOrWhitespace_ThrowsConfigurationException(string? value)
    {
        var ex = Assert.Throws<ParallelModelConfigurationException>(
            () => ValidationHelper.Required(value, "name"));

        Assert.Contains("name", ex.Message);
    }
}
