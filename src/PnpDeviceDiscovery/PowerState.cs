using System.ComponentModel;

namespace Anp.PnpDeviceDiscovery
{
    /// <summary>
    /// Device power states from ACPI/Windows wudfddi.h. 
    /// Values match Win32 DEVICE_POWER_STATE (Unspecified = 0 … Maximum = 5).
    /// </summary>
    public enum DevicePowerState : int
    {
        /// <summary>State not specified or unknown.</summary>
        [Description("Unspecified")]
        Unspecified = 0,

        /// <summary>Fully on and fully functional.</summary>
        [Description("D0 - Fully On")]
        D0 = 1,

        /// <summary>Low-power state; platform-specific behavior. Context typically preserved.</summary>
        [Description("D1 - Low Power")]
        D1 = 2,

        /// <summary>Deeper low-power state; longer latency to return to D0.</summary>
        [Description("D2 - Deeper Low Power")]
        D2 = 3,

        /// <summary>Off / deepest low-power state (may be D3hot or D3cold depending on platform).</summary>
        [Description("D3 - Off / Deepest Low Power")]
        D3 = 4,

        /// <summary>Sentinel upper-bound value used for array sizing; not an actual power state.</summary>
        [Description("Maximum (Sentinel)")]
        Maximum = 5
    }
}
