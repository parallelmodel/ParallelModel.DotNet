using System;
using System.Linq;
using System.Reflection;
using Xunit;

namespace ParallelModel.Sdk.UnitTests.Attributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class FeatureSelectionAttribute(string dataset, string modelselection,
        string impute, string preprocessing, string featureselection) : Attribute
    {
        public string Dataset { get; } = dataset;
        public string ModelSelection { get; } = modelselection;
        public string Impute { get; } = impute;
        public string Preprocessing { get; } = preprocessing;
        public string FeatureSelection { get; } = featureselection;

        public static TheoryData<string, string, string, string, string, string> GetRequests(
            Type testType, string methodName, Func<string, string[]> algorithmsFor)
        {
            MethodInfo method = testType.GetMethod(methodName)
                ?? throw new MissingMethodException(testType.FullName, methodName);

            TheoryData<string, string, string, string, string, string> requests = new();
            foreach (FeatureSelectionAttribute featureSelectionAttribute in method
                .GetCustomAttributes<FeatureSelectionAttribute>()
                .DistinctBy(attribute => (attribute.Dataset, attribute.ModelSelection, attribute.Impute,
                    attribute.Preprocessing, attribute.FeatureSelection)))
            {
                foreach (string algorithm in algorithmsFor(featureSelectionAttribute.Dataset))
                    requests.Add(featureSelectionAttribute.Dataset, featureSelectionAttribute.ModelSelection,
                        featureSelectionAttribute.Impute, featureSelectionAttribute.Preprocessing,
                        featureSelectionAttribute.FeatureSelection, algorithm);
            }

            return requests;
        }
    }
}
