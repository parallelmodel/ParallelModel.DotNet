using System.Reflection;
using Xunit;

namespace ParallelModel.Sdk.UnitTests.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class ModelSelectionAttribute(string dataset, string modelselection) : Attribute
{
    public string Dataset { get; } = dataset;
    public string ModelSelection { get; } = modelselection;

    public static TheoryData<string, string, string> GetRequests(
        Type testType, string methodName, Func<string, string[]> algorithmsFor)
    {
        MethodInfo method = testType.GetMethod(methodName)
            ?? throw new MissingMethodException(testType.FullName, methodName);
        TheoryData<string, string, string> requests = new();
        foreach (ModelSelectionAttribute attribute in method.GetCustomAttributes<ModelSelectionAttribute>()
            .DistinctBy(attribute => (attribute.Dataset, attribute.ModelSelection)))
        {
            foreach (string algorithm in algorithmsFor(attribute.Dataset))
                requests.Add(attribute.Dataset, attribute.ModelSelection, algorithm);
        }
        return requests;
    }
}
