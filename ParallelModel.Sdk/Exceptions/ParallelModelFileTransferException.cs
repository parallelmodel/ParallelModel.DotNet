namespace ParallelModel.Sdk.Exceptions
{
    /// <summary>
    /// Represents an error encountered during a file transfer.
    /// </summary>
    public sealed class ParallelModelFileTransferException : ParallelModelException
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ParallelModelFileTransferException"/> class.
        /// </summary>
        /// <param name="message">The message describing the error.</param>
        /// <param name="inner">The optional underlying exception that caused the error.</param>
        public ParallelModelFileTransferException(string message, Exception? inner = null)
            : base(message, inner) { }
    }
}