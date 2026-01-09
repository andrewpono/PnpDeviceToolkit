using System;
using System.Runtime.InteropServices;


namespace Anp.PnpDeviceDiscovery.Interop
{
    /// <summary>
    /// Collection of native methods supporting Device Interface access 
    /// using the Configuration Manager API (CfgMgr32.dll).
    /// </summary>
    internal static partial class NativeMethods
    {
        #region Constants

        // Flags for CM_Enumerate_Classes (partial), defined in CfgMgr32.h
        internal const uint CM_ENUMERATE_CLASSES_INTERFACE = 0x00000001; // Windows 8+

        // Flags for CM_Get_Device_Interface_List, CM_Get_Device_Interface_List_Size, defined in CfgMgr32.h
        internal const uint CM_GET_DEVICE_INTERFACE_LIST_PRESENT = 0x00000000; // present only (default)
        internal const uint CM_GET_DEVICE_INTERFACE_LIST_ALL_DEVICES = 0x00000001; // include phantom devices

        #endregion

        #region cfgmgr32 APIs

        /// <summary>Enumerates device setup or interface classes on the PC.</summary>
        /// <param name="ulClassIndex">Zero-based index. Start at 0 and increment 
        /// until CR_NO_SUCH_VALUE.</param>
        /// <param name="ClassGuid">Receives the class GUID at the given index.</param>
        /// <param name="ulFlags">Windows 8+: CM_ENUMERATE_CLASSES_INSTALLER
        /// or CM_ENUMERATE_CLASSES_INTERFACE. Use 0 on older systems.</param>
        /// <returns>CR_SUCCESS if a class is returned; otherwise a CONFIGRET error 
        /// (e.g., CR_NO_SUCH_VALUE).</returns>
        [DllImport(CfgMgr32, CharSet = CharSet.Unicode)]
        internal static extern CONFIGRET CM_Enumerate_Classes(
            uint ulClassIndex,
            out Guid ClassGuid,
            uint ulFlags = CM_ENUMERATE_CLASSES_INTERFACE);

        /// <summary>Gets the required character count for CM_Get_Device_Interface_List 
        /// (includes the final double null).</summary>
        /// <param name="pulLen">Receives the required length in characters, 
        /// including the terminating double null.</param>
        /// <param name="InterfaceClassGuid">Device interface class GUID.</param>
        /// <param name="pDeviceID">Optional device instance ID to filter; 
        /// null for all devices.</param>
        /// <param name="ulFlags">CM_GET_DEVICE_INTERFACE_LIST_PRESENT 
        /// or CM_GET_DEVICE_INTERFACE_LIST_ALL_DEVICES.</param>
        /// <returns>CR_SUCCESS on success; otherwise a CONFIGRET error.</returns>
        [DllImport(CfgMgr32, CharSet = CharSet.Unicode)]
        internal static extern CONFIGRET CM_Get_Device_Interface_List_Size(
            out uint pulLen,
            ref Guid InterfaceClassGuid,
            string pDeviceID,
            uint ulFlags);

        /// <summary>Retrieves a MULTI_SZ list of device interface symbolic link names for a class 
        /// (optionally a specific device).</summary>
        /// <param name="InterfaceClassGuid">Device interface class GUID.</param>
        /// <param name="pDeviceID">Optional device instance ID; 
        /// null to include all devices in the class.</param>
        /// <param name="Buffer">Caller-allocated character buffer that receives the MULTI_SZ result. 
        /// Entries are symbolic-link names; the list ends with an extra '\0'.</param>
        /// <param name="BufferLen">Length of Buffer in characters.</param>
        /// <param name="ulFlags">Same flags as CM_Get_Device_Interface_List_Size.</param>
        /// <returns>CR_SUCCESS on success; CR_BUFFER_SMALL if Buffer is too small; 
        /// otherwise a CONFIGRET error.</returns>
        [DllImport(CfgMgr32, CharSet = CharSet.Unicode)]
        internal static extern CONFIGRET CM_Get_Device_Interface_List(
            ref Guid InterfaceClassGuid,
            string pDeviceID,
            [Out] char[] Buffer,
            uint BufferLen,
            uint ulFlags);

        /// <summary>Gets a device interface property (Unified Device Property Model).</summary>
        /// <param name="deviceInterface">Device interface symbolic link name.</param>
        /// <param name="propertyKey">Property key.</param>
        /// <param name="propertyType">Receives the DEVPROPTYPE.</param>
        /// <param name="propertyBuffer">Destination buffer for the value, 
        /// or null to query the required size.</param>
        /// <param name="propertyBufferSize">In: buffer size in bytes (or 0). 
        /// Out: required/actual size in bytes.</param>
        /// <param name="ulFlags">Reserved; must be 0.</param>
        /// <returns>CR_SUCCESS on success; otherwise a CONFIGRET error.</returns>
        [DllImport(CfgMgr32, CharSet = CharSet.Unicode)]
        private static extern CONFIGRET CM_Get_Device_Interface_Property(
            string deviceInterface,
            in DEVPROPKEY propertyKey,
            out DEVPROPTYPE propertyType,
            [Out] byte[] propertyBuffer,
            ref uint propertyBufferSize,
            uint ulFlags = 0);

        /// <summary>Gets a device interface property (Unified Device Property Model).</summary>
        /// <param name="deviceInterface">Device interface symbolic link name.</param>
        /// <param name="propertyKey">Property key.</param>
        /// <param name="propertyType">Receives the DEVPROPTYPE.</param>
        /// <param name="propertyBuffer">Destination buffer for the value, 
        /// or null to query the required size.</param>
        /// <param name="propertyBufferSize">In: buffer size in bytes (or 0). 
        /// Out: required/actual size in bytes.</param>
        /// <returns>CR_SUCCESS on success; otherwise a CONFIGRET error.</returns>
        internal static CONFIGRET CM_Get_Device_Interface_Property(
            string deviceInterface,
            in DEVPROPKEY propertyKey,
            out DEVPROPTYPE propertyType,
            [Out] byte[] propertyBuffer,
            ref uint propertyBufferSize
            ) => CM_Get_Device_Interface_Property(deviceInterface, propertyKey, out propertyType, propertyBuffer, ref propertyBufferSize, 0);

        /// <summary>Gets the property keys supported by a device interface.</summary>
        /// <param name="pszDeviceInterface">Device interface symbolic link name.</param>
        /// <param name="propertyKeyArray">Pointer to a DEVPROPKEY array to receive keys, 
        /// or NULL to query the required count.</param>
        /// <param name="propertyKeyCount">In: array capacity in DEVPROPKEY units. 
        /// Out: required/returned count.</param>
        /// <param name="ulFlags">Reserved; must be 0.</param>
        /// <returns>CR_SUCCESS on success; otherwise a CONFIGRET error.</returns>
        [DllImport(CfgMgr32, CharSet = CharSet.Unicode)]
        private static extern CONFIGRET CM_Get_Device_Interface_Property_Keys(
            string pszDeviceInterface,
            [Out] DEVPROPKEY[] propertyKeyArray,
            ref uint propertyKeyCount,
            uint ulFlags = 0);

        /// <summary>Gets the property keys supported by a device interface.</summary>
        /// <param name="pszDeviceInterface">Device interface symbolic link name.</param>
        /// <param name="propertyKeyArray">Pointer to a DEVPROPKEY array to receive keys, 
        /// or NULL to query the required count.</param>
        /// <param name="propertyKeyCount">In: array capacity in DEVPROPKEY units. 
        /// Out: required/returned count.</param>
        /// <returns>CR_SUCCESS on success; otherwise a CONFIGRET error.</returns>
        internal static CONFIGRET CM_Get_Device_Interface_Property_Keys(
            string pszDeviceInterface,
            [Out] DEVPROPKEY[] propertyKeyArray,
            ref uint propertyKeyCount
            ) => CM_Get_Device_Interface_Property_Keys(pszDeviceInterface, propertyKeyArray, ref propertyKeyCount, 0);

        #endregion
    }
}
