using System.Reflection;

namespace ParallelModel.Sdk.UnitTests.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class PreprocessingAttribute(string dataset, string modelselection, string impute, string preprocessing) : Attribute
{
    public string Dataset { get; } = dataset;
    public string ModelSelection { get; } = modelselection;
    public string Impute { get; } = impute;
    public string Preprocessing { get; } = preprocessing;

    public static TheoryData<string, string, string, string, string> GetRequests(
        Type testType, string methodName, Func<string, string, string[]> algorithmsFor)
    {
        MethodInfo method = testType.GetMethod(methodName)
            ?? throw new MissingMethodException(testType.FullName, methodName);
        TheoryData<string, string, string, string, string> requests = new();
        foreach (PreprocessingAttribute attribute in method.GetCustomAttributes<PreprocessingAttribute>()
            .DistinctBy(attribute => (attribute.Dataset, attribute.ModelSelection, attribute.Impute, attribute.Preprocessing)))
        {
            foreach (string algorithm in algorithmsFor(attribute.Dataset, attribute.Preprocessing))
                requests.Add(attribute.Dataset, attribute.ModelSelection, attribute.Impute, attribute.Preprocessing, algorithm);
        }
        return requests;
    }
}
