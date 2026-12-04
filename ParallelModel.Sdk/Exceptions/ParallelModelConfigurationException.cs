namespace ParallelModel.Sdk.Exceptions

{
    /// <summary>
    /// Represents a missing or invalid SDK configuration value.
    /// </summary>
    public sealed class ParallelModelConfigurationException : ParallelModelException
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="ParallelModelConfigurationException"/> class.
        /// </summary>
        /// <param name="message">The message describing the error.</param>
        public ParallelModelConfigurationException(string message)
            : base(message) { }
    }
}