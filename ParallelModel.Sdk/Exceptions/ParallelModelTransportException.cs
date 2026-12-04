namespace ParallelModel.Sdk.Exceptions
{
    /// <summary>
    /// Represents a failure in the transport of an API request or response.
    /// </summary>
    public sealed class ParallelModelTransportException : ParallelModelException
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ParallelModelTransportException"/> class.
        /// </summary>
        /// <param name="message">The message describing the error.</param>
        /// <param name="inner">The optional underlying exception that caused the error.</param>
        public ParallelModelTransportException(string message, Exception? inner = null)
            : base(message, inner) { }
    }
}