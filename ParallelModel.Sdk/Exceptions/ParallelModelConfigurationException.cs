namespace ParallelModel.Sdk.Exceptions

{
    public sealed class ParallelModelConfigurationException : ParallelModelException
    {
        public ParallelModelConfigurationException(string message)
            : base(message) { }
    }
}