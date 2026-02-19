using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;


namespace Anp.PnpDeviceDiscovery.Diagnostics
{
    /// <summary>
    /// Minimal diagnostics router for the library.
    /// Consumers can optionally subscribe to <see cref="Error"/> to receive error notifications.
    /// </summary>
    public static class PnpDiag
    {
        /// <summary>
        /// Raised whenever the library reports an error. Always fires; handler runs on the caller’s thread.
        /// Static event - subscribers should be careful to avoid memory leaks by unsubscribing when no longer needed.
        /// </summary>
        public static event EventHandler<PnpError> Error;

        [DebuggerStepThrough]
        [Conditional("DEBUG")]
        internal static void Debug(
            string message,
            Exception ex = null,
            [CallerMemberName] string member = null,
            [CallerFilePath] string file = null)
            => DebugWrite("Debug", ComposeSource(file, member), message, ex);

        // Always log errors; also emit to the debug stream in DEBUG.
        [DebuggerStepThrough]
        internal static void ReportError(
            string message,
            Exception ex = null,
            [CallerMemberName] string member = null,
            [CallerFilePath] string file = null)
        {
            string source = ComposeSource(file, member);

            // Build args once
            var args = new PnpError(source, message, ex);

            // Raise the event (isolate each subscriber so one bad handler doesn't break the rest)
            var handler = Error;
            if (handler != null)
            {
                foreach (var d in handler.GetInvocationList())
                {
                    // .NET events use null as sender for static events or a singleton instance
                    try { ((EventHandler<PnpError>)d)(null, args); }
                    catch { /* never let subscriber throw back */ }
                }
            }

            // removed in Release by [Conditional]
            DebugWrite("Error", source, message, ex);
        }

        private static string ComposeSource(string file, string member)
        {
            // Class name ≈ file name (without extension).
            string type = null;
            if (!string.IsNullOrWhiteSpace(file))
            {
                try
                {
                    type = System.IO.Path.GetFileNameWithoutExtension(file);
                }
                catch { /* ignore */ }
            }

            if (string.IsNullOrWhiteSpace(type))
                return member ?? "Unknown";
            return (member != null) ? $"{type}.{member}" : type;
        }

        [Conditional("DEBUG")]
        private static void DebugWrite(string level, string source, string message, Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[{level}] {source}: {message}" + (ex != null ? $" Exception: {ex}" : ""));
        }
    }
}
