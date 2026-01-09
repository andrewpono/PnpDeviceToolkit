using System;


namespace Anp.PnpDeviceDiscovery.Diagnostics
{
    /// <summary>ReportError payload surfaced to consumers via <see cref="PnpDiag.Error"/>.</summary>
    public sealed class PnpError : EventArgs
    {
        /// <summary>
        /// Gets the date and time at which the event occurred or the data was recorded.
        /// </summary>
        public DateTime Timestamp { get; }

        /// <summary>
        /// Gets the source identifier associated with this instance.
        /// </summary>
        public string Source { get; }

        /// <summary>
        /// Gets the message associated with this instance.
        /// </summary>
        public string Message { get; }

        /// <summary>
        /// Gets the exception that caused the current operation to fail.
        /// </summary>
        public Exception Exception { get; }


        internal PnpError(string source, string message, Exception exception)
        {
            Timestamp = DateTime.Now;
            Source = source ?? "";
            Message = message ?? "";
            Exception = exception;
        }

        /// <summary>
        /// Returns a string that represents the current object, including the source, message, and exception details if
        /// available.
        /// </summary>
        /// <returns>A string containing the source and message. If an exception is present, its details are appended to the
        /// string.</returns>
        public override string ToString()
            => $"{Timestamp} {Source}: {Message}" + (Exception != null ? $" Exception: {Exception}" : "");
    }
}
