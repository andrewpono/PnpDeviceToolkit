using static Anp.PnpDeviceDiscovery.Interop.NativeMethods;

namespace Anp.PnpDeviceDiscovery
{
    /// <summary>
    /// Device presence.
    /// </summary>
    public enum DevicePresenceFilter : uint
    {
        /// <summary>
        /// All devices ever installed on the system.
        /// </summary>
        All = CM_GET_DEVICE_INTERFACE_LIST_ALL_DEVICES,

        /// <summary>
        /// Devices currently present on the system.
        /// </summary>
        Present = CM_GET_DEVICE_INTERFACE_LIST_PRESENT
    }
}
