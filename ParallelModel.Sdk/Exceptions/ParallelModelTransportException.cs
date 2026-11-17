namespace ParallelModel.Sdk.Exceptions
{
    public sealed class ParallelModelTransportException : ParallelModelException
    {
        public ParallelModelTransportException(string message, Exception? inner = null)
            : base(message, inner) { }
    }
}