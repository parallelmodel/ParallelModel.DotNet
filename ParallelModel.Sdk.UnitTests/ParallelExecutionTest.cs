namespace ParallelModel.Sdk.UnitTests;

public class ParallelExecutionTest
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public async Task Run(int id)
    {
        await Task.Delay(TimeSpan.FromSeconds(10));
    }
}