namespace ParallelModel.Sdk.Exceptions
{
    public sealed class ParallelModelResponseDecodeException : ParallelModelException
    {
        public ParallelModelResponseDecodeException(string message, Exception? inner = null)
            : base(message, inner) { }
    }
}