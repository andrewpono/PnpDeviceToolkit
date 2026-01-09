

namespace Anp.PnpDeviceDiscovery.Parsing
{
    internal static class FriendlyNameParser
    {
        /// <summary>
        /// Parses the port name (e.g. "COM3", "LPT1") from a device friendly name string.
        /// </summary>
        /// <param name="friendlyName">friendly name string, or description</param>
        /// <returns>Port name string if found, otherwise null.</returns>
        internal static string GetPortNameOrNull(string friendlyName)
        {
            // Look for (COMx) or (LPTx) pattern from the end of the string.
            // Avoids false positives on partial matches.
            return friendlyName.SubstringOrNull("(COM", ")", true) is string com
                ? $"COM{com}"
                : friendlyName.SubstringOrNull("(LPT", ")", true) is string lpt
                    ? $"LPT{lpt}"
                    : null;
        }
    }
}
