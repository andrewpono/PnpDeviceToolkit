using Anp.PnpDeviceDiscovery.Diagnostics;
using static Anp.PnpDeviceDiscovery.Interop.NativeMethods;

namespace Anp.PnpDeviceDiscovery
{
    /// <summary>
    /// Locates a device node (devnode) by device instance ID using the Configuration Manager (CfgMgr32) API.
    /// Returns a DEVINST handle that identifies the devnode.
    /// </summary>
    internal static class CmDevNodeLocator
    {
        /// <summary>
        /// Attempts to locate the device node associated with the specified instance ID.
        /// </summary>
        /// <remarks>This method includes phantom nodes (devices currently not present)
        /// when attempting to locate the device node.</remarks>
        /// <param name="instanceId">The instance ID of the device to locate.</param>
        /// <param name="devInst">When this method returns, contains opaque numeric handle
        /// the CfgMgr32 APIs use to identify/reference that devnode, or 0.</param>
        /// <returns>true if the device node was successfully located; otherwise, false.</returns>
        internal static bool TryLocateDevInst(string instanceId, out uint devInst)
        {
            devInst = 0;

            if (string.IsNullOrWhiteSpace(instanceId))
                return false;

            CONFIGRET cr = CM_Locate_DevNode(out devInst, instanceId);
            if (cr != CONFIGRET.CR_SUCCESS)
            {
                PnpDiag.ReportError($"{nameof(CM_Locate_DevNode)} failed for {instanceId}: {cr}");
                return false;
            }
            return true;
        }
    }
}
