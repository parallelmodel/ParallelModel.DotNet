namespace ParallelModel.Sdk.Exceptions
{
    /// <summary>
    /// Represents a failure to decode an API response.
    /// </summary>
    public sealed class ParallelModelResponseDecodeException : ParallelModelException
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ParallelModelResponseDecodeException"/> class.
        /// </summary>
        /// <param name="message">The message describing the error.</param>
        /// <param name="inner">The optional underlying exception that caused the error.</param>
        public ParallelModelResponseDecodeException(string message, Exception? inner = null)
            : base(message, inner) { }
    }
}