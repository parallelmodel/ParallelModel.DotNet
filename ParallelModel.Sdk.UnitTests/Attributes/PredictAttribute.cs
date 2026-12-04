using System.Reflection;

namespace ParallelModel.Sdk.UnitTests.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class PredictAttribute(
    string dataset, string modelselection, string impute, string preprocessing,
    string module, string algorithm, string predict, string predictiontype,
    double[] testinput) : Attribute
{
    public string Dataset { get; } = dataset;
    public string ModelSelection { get; } = modelselection;
    public string Impute { get; } = impute;
    public string Preprocessing { get; } = preprocessing;
    public string Module { get; } = module;
    public string Algorithm { get; } = algorithm;
    public string Predict
    {
        get;
    } = string.Equals(predict, "joblib", StringComparison.Ordinal)
        ? predict
        : throw new ArgumentException("Only Joblib prediction is supported.", nameof(predict));
    public string PredictionType { get; } = predictiontype;
    public double[] TestInput { get; } = testinput;

    public static TheoryData<string, string, string, string, string, string, string, string, double[]>
        GetRequests(Type testType, string methodName)
    {
        MethodInfo method = testType.GetMethod(methodName)
            ?? throw new MissingMethodException(testType.FullName, methodName);
        TheoryData<string, string, string, string, string, string, string, string, double[]> requests = new();
        foreach (PredictAttribute attribute in method.GetCustomAttributes<PredictAttribute>())
            requests.Add(attribute.Dataset, attribute.ModelSelection, attribute.Impute, attribute.Preprocessing,
                attribute.Module, attribute.Algorithm, attribute.Predict, attribute.PredictionType,
                attribute.TestInput);
        return requests;
    }
}
