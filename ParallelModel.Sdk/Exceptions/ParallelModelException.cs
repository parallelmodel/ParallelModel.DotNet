namespace ParallelModel.Sdk.Exceptions
{
    /// <summary>
    /// Serves as the base exception for ParallelModel SDK errors.
    /// </summary>
    public class ParallelModelException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ParallelModelException"/> class.
        /// </summary>
        /// <param name="message">The message describing the error.</param>
        /// <param name="inner">The optional underlying exception that caused the error.</param>
        public ParallelModelException(string message, Exception? inner = null)
            : base(message, inner) { }
    }
}