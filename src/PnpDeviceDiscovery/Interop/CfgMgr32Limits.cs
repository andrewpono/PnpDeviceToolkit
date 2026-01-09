

namespace Anp.PnpDeviceDiscovery.Interop
{
    /// <summary>
    /// Provides constant values that define size limits and defensive caps for device property values and related data
    /// structures used with the Windows Configuration Manager (CfgMgr32) API.
    /// </summary>
    /// <remarks>These limits are based on documented Windows constraints or are set defensively to prevent
    /// excessive resource usage when interacting with device properties and interfaces. The values are intended for use
    /// by internal components that interface with the CfgMgr32 API and related device property mechanisms.</remarks>
    internal static class CfgMgr32Limits
    {
        // UNICODE_STRING_MAX_BYTES == 0xFFFE == 65534 bytes, even (winnt.h).
        private const uint UnicodeStringMaxBytes = 0xFFFE;

        // Device property value maximum size (Microsoft: max size of any device property value).
        // https://learn.microsoft.com/en-us/windows-hardware/drivers/install/property-value-requirements
        internal const uint MaxDevicePropertyValueBytes = UnicodeStringMaxBytes;


        // Defensive size caps (not documented maxima):

        // Maximum number of characters (UTF-16 code units) in a device interface list (defensive).
        internal const uint MaxDeviceInterfaceListChars = 4_194_304;

        // Number of DEVPROPKEYs per device (defensive). 8K is a large number of properties,
        // but still take only a few hundred KB in managed memory.
        internal const uint MaxDevicePropertyKeyCount = 8192;        

        // Notification symbolic link payloads (defensive, aligns with UNICODE_STRING practical max).
        internal const uint MaxSymbolicLinkBytes = UnicodeStringMaxBytes;
    }
}
