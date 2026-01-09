using System.Runtime.InteropServices;
using static Anp.PnpDeviceDiscovery.Interop.NativeMethods;

namespace Anp.PnpDeviceDiscovery.Interop
{
    /// <summary>
    /// Provides constants for calculating field offsets and minimum buffer sizes related to the CM_NOTIFY_EVENT_DATA
    /// structure used in device notification interop scenarios.
    /// </summary>
    /// <remarks>This class is intended for internal use when working with native interop involving device
    /// notification events. The constants assist in correctly accessing fields within the CM_NOTIFY_EVENT_DATA
    /// structure and its associated unions when marshalling data between managed and unmanaged code.
    /// Since the CM_NOTIFY_EVENT_DATA struct has variable length string at the end is not marshaled directly.</remarks>
    internal static class CmNotifyEventDataLayout
    {
        // Offset of FilterType within CM_NOTIFY_EVENT_DATA (usually 0).
        internal static readonly int FilterTypeOffset;
        // Offset of SymbolicLink (the first WCHAR of the variable-length string). Usually 24.
        internal static readonly int SymbolicLinkOffset;
        // Minimum bytes required so SymbolicLink[0] is addressable.
        internal static readonly int MinBytes;

        // .ToInt32() + checked math protects against unlikely drift/corruption.
        static CmNotifyEventDataLayout()
        {
            // Offset of FilterType within CM_NOTIFY_EVENT_DATA.
            FilterTypeOffset =
                Marshal.OffsetOf<CM_NOTIFY_EVENT_DATA>(nameof(CM_NOTIFY_EVENT_DATA.FilterType)).ToInt32();

            // Offset of the union field "u" within CM_NOTIFY_EVENT_DATA.
            int unionOffset =
                Marshal.OffsetOf<CM_NOTIFY_EVENT_DATA>(nameof(CM_NOTIFY_EVENT_DATA.u)).ToInt32();

            // Offset of DeviceInterface within the union (usually 0).
            int deviceInterfaceOffsetInUnion =
                Marshal.OffsetOf<CM_NOTIFY_EVENT_DATA_UNION>(nameof(CM_NOTIFY_EVENT_DATA_UNION.DeviceInterface)).ToInt32();

            // Offset of SymbolicLink (the first WCHAR of the variable-length string)
            int symLinkOffsetInDeviceInterface =
                Marshal.OffsetOf<CM_NOTIFY_EVENT_DATA_DEVICE_INTERFACE>(nameof(CM_NOTIFY_EVENT_DATA_DEVICE_INTERFACE.SymbolicLink)).ToInt32();

            SymbolicLinkOffset = checked(unionOffset + deviceInterfaceOffsetInUnion + symLinkOffsetInDeviceInterface);

            MinBytes = checked(SymbolicLinkOffset + sizeof(char));
        }
    }
}
