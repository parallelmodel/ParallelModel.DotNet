namespace ParallelModel.Sdk.UnitTests.Models
{
    internal sealed record DatasetFixture(Guid BlobId, string FileFormat,
        IReadOnlyList<string> FeatureColumns, string? TargetColumn, string SourcePath, DatasetProfile Profile);

    internal enum DatasetTaskType
    {
        BinaryClassification, MulticlassClassification, MultilabelClassification,
        Regression, MultiOutputRegression, Unsupervised
    }

    internal enum DatasetFeatureType
    {
        Numerical, Text, SparseNumerical
    }

    internal sealed record DatasetProfile(DatasetTaskType TaskType,
        DatasetFeatureType FeatureType = DatasetFeatureType.Numerical,
        bool AllowLeaveOneOut = false)
    {
        public bool IsClassification => TaskType is DatasetTaskType.BinaryClassification
            or DatasetTaskType.MulticlassClassification;
        public bool IsRegression => TaskType == DatasetTaskType.Regression;
        public string EstimatorType => IsRegression ? "Ridge" : "LogisticRegression";
    }
}