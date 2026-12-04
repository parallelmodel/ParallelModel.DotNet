using ParallelModel.Sdk.UnitTests.Attributes;

namespace ParallelModel.Sdk.UnitTests;

[Collection("Decomposition")]
public sealed class DecompositionNumerical
{
    private static readonly string[] Algorithms = { "DictionaryLearning", "FactorAnalysis", "FastICA",
        "IncrementalPCA", "KernelPCA", "MiniBatchDictionaryLearning", "MiniBatchSparsePCA", "PCA",
        "SparsePCA", "TruncatedSVD" };

    public static TheoryData<string, string, string, string> DecompositionRequests =>
        ImputeAttribute.GetRequests(typeof(DecompositionNumerical), nameof(Run), DecompositionAlgorithmsFor);

    private static string[] DecompositionAlgorithmsFor(string datasetName) => datasetName switch
    {
        "LoadBreastCancer" => [.. Algorithms, "NMF", "MiniBatchNMF"],
        _ => Algorithms
    };

    [Theory(Skip = "The supplied Decomposition SDK only supports text input with internal evaluation; numerical train/test fit-transform is unsupported.")]
    [Trait("Category", "Integration")]
    [MemberData(nameof(DecompositionRequests))]
    [Impute("LoadDiabetes", "TrainTestSplit", "SimpleImputer")]
    [Impute("LoadDiabetes", "TrainTestSplit", "KNNImputer")]
    [Impute("LoadDiabetes", "TrainTestSplit", "IterativeImputer")]
    [Impute("LoadBreastCancer", "TrainTestSplit", "SimpleImputer")]
    [Impute("LoadBreastCancer", "TrainTestSplit", "KNNImputer")]
    [Impute("LoadBreastCancer", "TrainTestSplit", "IterativeImputer")]
    public Task Run(string datasetName, string selectionName, string impute, string name)
    {
        throw new NotSupportedException("Numerical decomposition requires a numerical SDK/controller/worker contract.");
    }
}
