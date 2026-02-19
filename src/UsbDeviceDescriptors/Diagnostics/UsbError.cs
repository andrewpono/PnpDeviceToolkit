using System;


namespace Anp.UsbDeviceDescriptors.Diagnostics
{
    /// <summary>ReportError payload surfaced to consumers via <see cref="UsbDiag.Error"/>.</summary>
    public sealed class UsbError : EventArgs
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


        /// <summary>
        /// Initializes a new <see cref="UsbError"/> event argument.
        /// Captures <see cref="DateTime.Now"/> as the <see cref="Timestamp"/>.
        /// <c>null</c> values for <paramref name="source"/> and <paramref name="message"/>
        /// are normalised to empty strings.
        /// </summary>
        internal UsbError(string source, string message, Exception exception)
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
