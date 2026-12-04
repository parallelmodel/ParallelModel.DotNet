using System;
using System.Linq;
using System.Reflection;
using Xunit;

namespace ParallelModel.Sdk.UnitTests.Attributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class DatasetAttribute(string dataset) : Attribute
    {
        public string Dataset { get; } = dataset;

        public static TheoryData<string, string> GetRequests(
            Type testType, string methodName, Func<string, string[]> algorithmsFor)
        {
            MethodInfo method = testType.GetMethod(methodName)
                ?? throw new MissingMethodException(testType.FullName, methodName);

            TheoryData<string, string> requests = new();
            foreach (DatasetAttribute datasetAttribute in method
                .GetCustomAttributes<DatasetAttribute>()
                .DistinctBy(attribute => attribute.Dataset))
            {
                foreach (string algorithm in algorithmsFor(datasetAttribute.Dataset))
                    requests.Add(datasetAttribute.Dataset, algorithm);
            }

            return requests;
        }
    }
}
