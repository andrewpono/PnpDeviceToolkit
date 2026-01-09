using System.Runtime.InteropServices;


namespace Anp.PnpDeviceDiscovery.Interop
{
    /// <summary>
    /// Collection of native methods supporting devnode access 
    /// using the Configuration Manager API (CfgMgr32.dll).
    /// </summary>
    internal static partial class NativeMethods
    {
        #region Constants

        // Flags for CM_Locate_DevNode (partial), defined in CfgMgr32.h
        internal const uint CM_LOCATE_DEVNODE_NORMAL = 0x00000000;  // present devices only (default)
        internal const uint CM_LOCATE_DEVNODE_PHANTOM = 0x00000001; // include both present and phantom devices

        #endregion

        #region Structures

        /// <summary>
        /// Power data structure for a device instance, used to retrieve the
        /// power state and other power-related information. Defined in wdm.h.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct CM_POWER_DATA // subset
        {
            public uint PD_Size;
            public DevicePowerState PD_MostRecentPowerState;
            // more fields follow, but only first two are used
        }
        #endregion

        #region cfgmgr32 APIs

        /// <summary>Retrieves a DEVINST handle for a device instance ID, 
        /// or the root devnode when pDeviceID is null.</summary>
        /// <param name="pdnDevInst">Receives the DEVINST handle.</param>
        /// <param name="pDeviceID">Optional device instance ID; null for the root devnode.</param>
        /// <param name="ulFlags">CM_LOCATE_DEVNODE_NORMAL, CM_LOCATE_DEVNODE_PHANTOM, 
        /// or CM_LOCATE_DEVNODE_CANCELREMOVE.</param>
        /// <returns>CR_SUCCESS on success; otherwise a CONFIGRET error.</returns>
        [DllImport(CfgMgr32, CharSet = CharSet.Unicode)]
        internal static extern CONFIGRET CM_Locate_DevNode(
            out uint pdnDevInst,
            string pDeviceID,
            uint ulFlags = CM_LOCATE_DEVNODE_PHANTOM);

        /// <summary>Gets a device-instance property (Unified Device Property Model).</summary>
        /// <param name="dnDevInst">DEVINST handle.</param>
        /// <param name="propertyKey">Property key.</param>
        /// <param name="propertyType">Receives the DEVPROPTYPE.</param>
        /// <param name="propertyBuffer">Destination buffer for the value, or null to query the required size.</param>
        /// <param name="propertyBufferSize">In: buffer size in bytes (or 0). Out: required/actual size in bytes.</param>
        /// <param name="ulFlags">Reserved; must be 0.</param>
        /// <returns>CR_SUCCESS on success; otherwise a CONFIGRET error.</returns>
        [DllImport(CfgMgr32, CharSet = CharSet.Unicode)]
        private static extern CONFIGRET CM_Get_DevNode_Property(
            uint dnDevInst,
            in DEVPROPKEY propertyKey,
            out DEVPROPTYPE propertyType,
            [Out] byte[] propertyBuffer,
            ref uint propertyBufferSize,
            uint ulFlags = 0);

        /// <summary>Gets a device-instance property (Unified Device Property Model).</summary>
        /// <param name="dnDevInst">DEVINST handle.</param>
        /// <param name="propertyKey">Property key.</param>
        /// <param name="propertyType">Receives the DEVPROPTYPE.</param>
        /// <param name="propertyBuffer">Destination buffer for the value, or null to query the required size.</param>
        /// <param name="propertyBufferSize">In: buffer size in bytes (or 0). Out: required/actual size in bytes.</param>
        /// <returns>CR_SUCCESS on success; otherwise a CONFIGRET error.</returns>
        internal static CONFIGRET CM_Get_DevNode_Property(
            uint dnDevInst,
            in DEVPROPKEY propertyKey,
            out DEVPROPTYPE propertyType,
            [Out] byte[] propertyBuffer,
            ref uint propertyBufferSize
            ) => CM_Get_DevNode_Property(dnDevInst, in propertyKey, out propertyType, propertyBuffer, ref propertyBufferSize, 0);


        /// <summary>Gets the property keys supported by a device instance.</summary>
        /// <param name="dnDevInst">DEVINST handle.</param>
        /// <param name="propertyKeyArray">Pointer to a DEVPROPKEY array to receive keys, 
        /// or NULL to query the required count.</param>
        /// <param name="propertyKeyCount">In: array capacity in DEVPROPKEY units. 
        /// Out: required/returned count.</param>
        /// <param name="ulFlags">Reserved; must be 0.</param>
        /// <returns>CR_SUCCESS on success; otherwise a CONFIGRET error.</returns>
        [DllImport(CfgMgr32, CharSet = CharSet.Unicode)]
        private static extern CONFIGRET CM_Get_DevNode_Property_Keys(
            uint dnDevInst,
            [Out] DEVPROPKEY[] propertyKeyArray,
            ref uint propertyKeyCount,
            uint ulFlags = 0);

        /// <summary>Gets the property keys supported by a device instance.</summary>
        /// <param name="dnDevInst">DEVINST handle.</param>
        /// <param name="propertyKeyArray">Pointer to a DEVPROPKEY array to receive keys, 
        /// or NULL to query the required count.</param>
        /// <param name="propertyKeyCount">In: array capacity in DEVPROPKEY units. 
        /// Out: required/returned count.</param>
        /// <returns>CR_SUCCESS on success; otherwise a CONFIGRET error.</returns>
        internal static CONFIGRET CM_Get_DevNode_Property_Keys(
            uint dnDevInst,
            [Out] DEVPROPKEY[] propertyKeyArray,
            ref uint propertyKeyCount
            ) => CM_Get_DevNode_Property_Keys(dnDevInst, propertyKeyArray, ref propertyKeyCount, 0);

        #endregion
    }
}
