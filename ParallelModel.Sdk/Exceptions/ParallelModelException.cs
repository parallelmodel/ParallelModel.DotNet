namespace ParallelModel.Sdk.Exceptions
{
    public class ParallelModelException : Exception
    {
        public ParallelModelException(string message, Exception? inner = null)
            : base(message, inner) { }
    }
}