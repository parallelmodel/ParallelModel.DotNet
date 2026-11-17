namespace ParallelModel.Sdk.Exceptions
{
    public sealed class ParallelModelFileTransferException : ParallelModelException
    {
        public ParallelModelFileTransferException(string message, Exception? inner = null)
            : base(message, inner) { }
    }
}