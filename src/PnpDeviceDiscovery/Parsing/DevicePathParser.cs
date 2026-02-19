using System;
using System.Globalization;


namespace Anp.PnpDeviceDiscovery.Parsing
{
    internal static class DevicePathParser
    {
        // length of hex strings for VID and PID, in characters.
        private const int idHexLength = 4;

        /// <summary>
        /// Parse the device path for VID and PID values, if present.
        /// </summary>
        /// <remarks>Microsoft documents the USB hardware ID format explicitly 
        /// (e.g., USB\VID_046D&amp;PID_C534REV_0001).</remarks>
        /// <param name="devicePath">device path to parse</param>
        /// <returns>VID and PID values as tuple if found, otherwise nulls.</returns>
        internal static (ushort? vid, ushort? pid) GetVidPidOrNull(string devicePath)
        {
            if (string.IsNullOrWhiteSpace(devicePath))
                return (null, null);

            ushort? ParseHexOrNull(string s)
                => s != null && ushort.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v)
                   ? (ushort?)v : null;

            var vid = ParseHexOrNull(devicePath.SubstringOrNull("vid_", idHexLength));
            var pid = ParseHexOrNull(devicePath.SubstringOrNull("pid_", idHexLength));
            // return tuple
            return (vid, pid);
        }

        /// <summary>
        /// Parse the device path for a class GUID, if present.
        /// </summary>
        /// <param name="devicePath">device path to parse</param>
        /// <returns>Class GUID if found, otherwise null.</returns>
        internal static Guid? GetClassGuidOrNull(string devicePath)
        {
            // look for a GUID in braces {} from the end of the string.
            return devicePath.SubstringOrNull("{", "}", true) is string guidStr && Guid.TryParse(guidStr, out Guid guid)
                ? guid
                : (Guid?)null;
        }
    }
}
