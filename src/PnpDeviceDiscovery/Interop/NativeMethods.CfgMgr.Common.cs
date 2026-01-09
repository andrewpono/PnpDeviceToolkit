using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Anp.PnpDeviceDiscovery.Interop
{
    // Common native methods and constants for the Configuration Manager (CfgMgr32) API.
    internal static partial class NativeMethods
    {
        private const string CfgMgr32 = "CfgMgr32.dll";

        // CONFIGRET: the complete set of CR_* return codes, defined in CfgMgr32.h
        internal enum CONFIGRET
        {
            CR_SUCCESS = 0x00000000,
            CR_DEFAULT = 0x00000001,
            CR_OUT_OF_MEMORY = 0x00000002,
            CR_INVALID_POINTER = 0x00000003,
            CR_INVALID_FLAG = 0x00000004,
            CR_INVALID_DEVNODE = 0x00000005,
            CR_INVALID_RES_DES = 0x00000006,
            CR_INVALID_LOG_CONF = 0x00000007,
            CR_INVALID_ARBITRATOR = 0x00000008,
            CR_INVALID_NODELIST = 0x00000009,
            CR_DEVNODE_HAS_REQS = 0x0000000A,
            CR_INVALID_RESOURCEID = 0x0000000B,
            CR_DLVXD_NOT_FOUND = 0x0000000C,
            CR_NO_SUCH_DEVNODE = 0x0000000D,
            CR_NO_MORE_LOG_CONF = 0x0000000E,
            CR_NO_MORE_RES_DES = 0x0000000F,
            CR_ALREADY_SUCH_DEVNODE = 0x00000010,
            CR_INVALID_RANGE_LIST = 0x00000011,
            CR_INVALID_RANGE = 0x00000012,
            CR_FAILURE = 0x00000013,
            CR_NO_SUCH_LOGICAL_DEV = 0x00000014,
            CR_CREATE_BLOCKED = 0x00000015,
            CR_NOT_SYSTEM_VM = 0x00000016,
            CR_REMOVE_VETOED = 0x00000017,
            CR_APM_VETOED = 0x00000018,
            CR_INVALID_LOAD_TYPE = 0x00000019,
            CR_BUFFER_SMALL = 0x0000001A,
            CR_NO_ARBITRATOR = 0x0000001B,
            CR_NO_REGISTRY_HANDLE = 0x0000001C,
            CR_REGISTRY_ERROR = 0x0000001D,
            CR_INVALID_DEVICE_ID = 0x0000001E,
            CR_INVALID_DATA = 0x0000001F,
            CR_INVALID_API = 0x00000020,
            CR_DEVLOADER_NOT_READY = 0x00000021,
            CR_NEED_RESTART = 0x00000022,
            CR_NO_MORE_HW_PROFILES = 0x00000023,
            CR_DEVICE_NOT_THERE = 0x00000024,
            CR_NO_SUCH_VALUE = 0x00000025,
            CR_WRONG_TYPE = 0x00000026, // setting property to wrong type, n/a for getter
            CR_INVALID_PRIORITY = 0x00000027,
            CR_NOT_DISABLEABLE = 0x00000028,
            CR_FREE_RESOURCES = 0x00000029,
            CR_QUERY_VETOED = 0x0000002A,
            CR_CANT_SHARE_IRQ = 0x0000002B,
            CR_NO_DEPENDENT = 0x0000002C,
            CR_SAME_RESOURCES = 0x0000002D,
            CR_NO_SUCH_REGISTRY_KEY = 0x0000002E,
            CR_INVALID_MACHINENAME = 0x0000002F,
            CR_REMOTE_COMM_FAILURE = 0x00000030,
            CR_MACHINE_UNAVAILABLE = 0x00000031,
            CR_NO_CM_SERVICES = 0x00000032,
            CR_ACCESS_DENIED = 0x00000033,
            CR_CALL_NOT_IMPLEMENTED = 0x00000034,
            CR_INVALID_PROPERTY = 0x00000035,
            CR_DEVICE_INTERFACE_ACTIVE = 0x00000036,
            CR_NO_SUCH_DEVICE_INTERFACE = 0x00000037,
            CR_INVALID_REFERENCE_STRING = 0x00000038,
            CR_INVALID_CONFLICT_LIST = 0x00000039,
            CR_INVALID_INDEX = 0x0000003A,
            CR_INVALID_STRUCTURE_SIZE = 0x0000003B
        }

        #region DEVPROPKEY
        // DEVPROPKEY fmtid for device properties that correspond to the SetupAPI SPDRP_XXX device properties
        private static readonly Guid deviceRegPropertyGuid = new Guid(0xa45c254e, 0xdf1c, 0x4efd, 0x80, 0x20, 0x67, 0xd1, 0x46, 0xa8, 0x50, 0xe0);

        // Device properties. These DEVPKEYs correspond to the SetupAPI SPDRP_XXX device properties. Defined in devpkey.h
        internal static readonly DEVPROPKEY DEVPKEY_Device_Manufacturer = new DEVPROPKEY(deviceRegPropertyGuid, 13); // DEVPROP_TYPE.STRING
        internal static readonly DEVPROPKEY DEVPKEY_Device_DeviceDesc = new DEVPROPKEY(deviceRegPropertyGuid, 2);  // DEVPROP_TYPE.STRING
        internal static readonly DEVPROPKEY DEVPKEY_Device_FriendlyName = new DEVPROPKEY(deviceRegPropertyGuid, 14); // DEVPROP_TYPE.STRING
        internal static readonly DEVPROPKEY DEVPKEY_Device_LocationInfo = new DEVPROPKEY(deviceRegPropertyGuid, 15); // DEVPROP_TYPE.STRING
        internal static readonly DEVPROPKEY DEVPKEY_Device_Class = new DEVPROPKEY(deviceRegPropertyGuid, 9);  // DEVPROP_TYPE.STRING
        internal static readonly DEVPROPKEY DEVPKEY_Device_Service = new DEVPROPKEY(deviceRegPropertyGuid, 6);  // DEVPROP_TYPE.STRING 
        internal static readonly DEVPROPKEY DEVPKEY_Device_EnumeratorName = new DEVPROPKEY(deviceRegPropertyGuid, 24); // DEVPROP_TYPE.STRING
        internal static readonly DEVPROPKEY DEVPKEY_Device_Address = new DEVPROPKEY(deviceRegPropertyGuid, 30); // DEVPROP_TYPE.UINT32
        internal static readonly DEVPROPKEY DEVPKEY_Device_PowerData = new DEVPROPKEY(deviceRegPropertyGuid, 32); // DEVPROP_TYPE.BINARY
        //internal static readonly DEVPROPKEY DEVPKEY_Device_ClassGuid = new DEVPROPKEY(deviceRegPropertyGuid, 10); // DEVPROP_TYPE.GUID, class guid
        //internal static readonly DEVPROPKEY DEVPKEY_Device_Driver = new DEVPROPKEY(deviceRegPropertyGuid, 11); // DEVPROP_TYPE.STRING, not driver name

        // Common DEVPKEY used to retrieve the display name for an object, defined in devpkey.h
        internal static readonly DEVPROPKEY DEVPKEY_NAME = new DEVPROPKEY
            (new Guid(0xb725f130, 0x47ef, 0x101a, 0xa5, 0xf1, 0x02, 0x60, 0x8c, 0x9e, 0xeb, 0xac), 10); // DEVPROP_TYPE.STRING

        // Common DEVPKEY used to retrieve the device instance ID associated with devices and device interfaces, defined in devpkey.h
        internal static readonly DEVPROPKEY DEVPKEY_Device_InstanceId = new DEVPROPKEY
            (new Guid(0x78c34fc8, 0x104a, 0x4aca, 0x9e, 0xa4, 0x52, 0x4d, 0x52, 0x99, 0x6e, 0x57), 256); // DEVPROP_TYPE.STRING

        // Device interface properties, defined in devpkey.h
        internal static readonly DEVPROPKEY DEVPKEY_DeviceInterface_ClassGuid = new DEVPROPKEY
            (new Guid(0x026e516e, 0xb814, 0x414b, 0x83, 0xcd, 0x85, 0x6d, 0x6f, 0xef, 0x48, 0x22), 4); // DEVPROP_TYPE.GUID

        // Device's relations, defined in devpkey.h
        internal static readonly DEVPROPKEY DEVPKEY_Device_Parent = new DEVPROPKEY
            (new Guid(0x4340a6c5, 0x93fa, 0x4706, 0x97, 0x2c, 0x7b, 0x64, 0x80, 0x08, 0xa5, 0xa7), 8); // DEVPROP_TYPE.STRING

        // Other Device properties, defined in devpkey.h
        internal static readonly DEVPROPKEY DEVPKEY_Device_IsPresent = new DEVPROPKEY
            (new Guid(0x540b947e, 0x8b40, 0x45bc, 0xa8, 0xa2, 0x6a, 0x0b, 0x89, 0x4c, 0xbd, 0xa2), 5); // DEVPROP_TYPE.BOOL

        // Serial device friendly name, defined in propkey.h
        internal static readonly DEVPROPKEY DEVPKEY_DeviceInterface_Serial_PortName = new DEVPROPKEY
            (new Guid(0x4c6bf15c, 0x4c03, 0x4aac, 0x91, 0xf5, 0x64, 0xc0, 0xf8, 0x52, 0xbc, 0xf4), 4); // DEVPROP_TYPE.STRING

        // The port where the printer is located, defined in propkey.h
        internal static readonly DEVPROPKEY DEVPKEY_DeviceInterface_PrinterPortName = new DEVPROPKEY
            (new Guid(0xeec7b761, 0x6f94, 0x41b1, 0x94, 0x9f, 0xc7, 0x29, 0x72, 0x0d, 0xd1, 0x3c), 12); // DEVPROP_TYPE.STRING

        /// <summary>
        /// Represents a device property key in the Unified Device Property Model.
        /// The pair <see cref="fmtid"/> + <see cref="pid"/> uniquely identifies a
        /// device or interface property. Defined in Devpropdef.h:
        /// // https://github.com/tpn/winsdk-10/blob/master/Include/10.0.10240.0/shared/devpkey.h
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct DEVPROPKEY
        {
            /// <summary>
            /// A GUID that identifies the property set (format identifier - FMTID).
            /// </summary>
            public Guid fmtid;

            /// <summary>
            /// Property identifier (PID) within the <see cref="fmtid"/> set. Must be >= 2.
            /// </summary>
            public uint pid;

            /// <summary>
            /// Initializes a new instance of the <see cref="DEVPROPKEY"/> structure with the specified format
            /// identifier and property identifier.
            /// </summary>
            /// <param name="guid">GUID that represents the format identifier (FMTID) for the property.</param>
            /// <param name="pid">The property identifier (PID) that specifies the property within the format.</param>
            public DEVPROPKEY(Guid guid, uint pid)
            {
                this.fmtid = guid;
                this.pid = pid;
            }

            // Development use only.
            public DEVPROPKEY(uint a, ushort b, ushort c, byte d, byte e, byte f, byte g, byte h, byte i, byte j, byte k, uint pid)
            {
                fmtid = new Guid(a, b, c, d, e, f, g, h, i, j, k);
                this.pid = pid;
            }

            public override string ToString() => $"fmtid: {fmtid:B} pid: {pid}";
        }
        #endregion

        #region DEVPROPTYPE
        // DEVPROPTYPE base types (lower 12 bits). Defined in devpropdef.h.
        internal enum DEVPROPTYPE : uint
        {
            Empty = 0x00000000,
            Null = 0x00000001,
            SByte = 0x00000002,
            Byte = 0x00000003,
            Int16 = 0x00000004,
            UInt16 = 0x00000005,
            Int32 = 0x00000006,
            UInt32 = 0x00000007,
            Int64 = 0x00000008,
            UInt64 = 0x00000009,
            Float = 0x0000000A,
            Double = 0x0000000B,
            Decimal = 0x0000000C,
            Guid = 0x0000000D,
            Currency = 0x0000000E,
            Date = 0x0000000F, // OLE Automation date
            FileTime = 0x00000010,
            Boolean = 0x00000011,
            String = 0x00000012,
            SecurityDescriptor = 0x00000013,
            SecurityDescriptorString = 0x00000014,
            DevPropKey = 0x00000015,
            DevPropType = 0x00000016,
            // 0x00000017 is ERROR (Win32 error code)
            Error = 0x00000017,
            NtStatus = 0x00000018,
            StringIndirect = 0x00000019,

            StringList = String | DEVPROP_TYPEMOD_LIST, // Multi-sz-string list
            Binary = Byte | DEVPROP_TYPEMOD_ARRAY, // Custom binary data
        }

        // Type is an array of fixed-sized elements
        private const uint DEVPROP_TYPEMOD_ARRAY = 0x00001000;

        // Type is a list of variable-sized elements
        private const uint DEVPROP_TYPEMOD_LIST = 0x00002000;

        // mask for base DEVPROP_TYPE_ values
        private const uint DEVPROP_MASK_TYPE = 0x00000FFF;

        // mask for DEVPROP_TYPEMOD_ type modifiers
        private const uint DEVPROP_MASK_TYPEMOD = 0x0000F000;

        /// <summary>
        /// Strips any type modifiers from a DEVPROPTYPE value, returning just the base type.
        /// </summary>
        /// <param name="type">DEVPROPTYPE value</param>
        /// <returns>DEVPROPTYPE value stripped of modifiers</returns>
        internal static DEVPROPTYPE GetBaseType(DEVPROPTYPE type)
        {
            return (DEVPROPTYPE)((uint)type & DEVPROP_MASK_TYPE);
        }
        #endregion

        /// <summary>
        /// Converts a CONFIGRET code to the corresponding Win32 error code.
        /// Returns defaultError if no mapping exists.
        /// </summary>
        /// <param name="cmReturnCode">CONFIGRET code from a Configuration Manager routine</param>
        /// <param name="defaultError">Fallback Win32 error code if no mapping is found.</param>
        /// <returns>
        /// The Win32 system-error code that corresponds to <paramref name="cmReturnCode"/>, or
        /// <paramref name="defaultError"/> if no mapping exists.
        /// </returns>
        [DllImport(CfgMgr32, SetLastError = false)]
        internal static extern int CM_MapCrToWin32Err(
            [In] CONFIGRET cmReturnCode,
            [In] int defaultError);

        /// <summary>
        /// Throws an exception if the specified configuration result indicates an error.
        /// </summary>
        /// <remarks>Maps the configuration result code to a Win32 error code and includes
        /// both the original configuration result and the mapped error code in the exception details.</remarks>
        /// <param name="cr">The configuration result code to evaluate.</param>
        /// <param name="api">The name of the API that produced the configuration result, used for error reporting.</param>
        /// <exception cref="Win32Exception">Thrown when <paramref name="cr"/> indicates a failure. 
        /// The exception contains the corresponding Win32 error code and a message describing the failure.</exception>
        internal static void ThrowOnCfgError(CONFIGRET cr, string api)
        {
            if (cr == CONFIGRET.CR_SUCCESS)
                return;

            //Debug.WriteLine($"{api} failed with an error: {cr}");

            int win32 = CM_MapCrToWin32Err(cr, (int)WinError.ERROR_INVALID_FUNCTION);

            // Preserve both pieces of information.
            throw new Win32Exception(win32, $"{api} failed: {cr}");
        }
    }
}
