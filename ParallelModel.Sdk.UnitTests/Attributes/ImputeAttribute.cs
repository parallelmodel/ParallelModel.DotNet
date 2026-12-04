using System.Reflection;
using Xunit;

namespace ParallelModel.Sdk.UnitTests.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ImputeAttribute(string dataset, string modelselection, string impute) : Attribute
{
    public string Dataset { get; } = dataset;
    public string ModelSelection { get; } = modelselection;
    public string Impute { get; } = impute;

    public static TheoryData<string, string, string, string> GetRequests(
        Type testType, string methodName, Func<string, string[]> algorithmsFor)
    {
        MethodInfo method = testType.GetMethod(methodName)
            ?? throw new MissingMethodException(testType.FullName, methodName);
        TheoryData<string, string, string, string> requests = new();
        foreach (ImputeAttribute attribute in method.GetCustomAttributes<ImputeAttribute>()
            .DistinctBy(attribute => (attribute.Dataset, attribute.ModelSelection, attribute.Impute)))
        {
            foreach (string algorithm in algorithmsFor(attribute.Dataset))
                requests.Add(attribute.Dataset, attribute.ModelSelection, attribute.Impute, algorithm);
        }
        return requests;
    }
}
