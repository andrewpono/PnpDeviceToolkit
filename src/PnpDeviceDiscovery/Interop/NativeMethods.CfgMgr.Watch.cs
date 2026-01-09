using System;
using System.Runtime.InteropServices;


namespace Anp.PnpDeviceDiscovery.Interop
{
    /// <summary>
    /// Collection of native methods supporting device notifications 
    /// using the Configuration Manager API (CfgMgr32.dll).
    /// </summary>
    internal static partial class NativeMethods
    {
        //Maximum length allowed for a device ID, defined in CfgMgr32.h
        private const int MAX_DEVICE_ID_LEN = 200;

        /// <summary>
        /// Identifies the type of notification filter that is used in a call 
        /// to the CM_Register_Notification function.
        /// </summary>
        internal enum CM_NOTIFY_FILTER_TYPE
        {
            /// <summary>
            /// The filter is for a device interface.
            /// </summary>
            CM_NOTIFY_FILTER_TYPE_DEVICEINTERFACE = 0,
            /// <summary>
            /// The filter is for a device handle.
            /// </summary>
            CM_NOTIFY_FILTER_TYPE_DEVICEHANDLE = 1,
            /// <summary>
            /// The filter is for a device instance.
            /// </summary>
            CM_NOTIFY_FILTER_TYPE_DEVICEINSTANCE = 2,
        }

        /// <summary>
        /// Represents flags used to filter notifications for device interface events.
        /// </summary>
        [Flags]
        internal enum FilterFlags : uint
        {
            None = 0,
            CM_NOTIFY_FILTER_FLAG_ALL_INTERFACE_CLASSES = 0x00000001
        }

        /// <summary>
        /// The CM_NOTIFY_ACTION enumeration identifies the PnP notification action 
        /// for a callback function.
        /// </summary>
        internal enum CM_NOTIFY_ACTION : uint
        {
            CM_NOTIFY_ACTION_DEVICEINTERFACEARRIVAL = 0,
            CM_NOTIFY_ACTION_DEVICEINTERFACEREMOVAL = 1,
            CM_NOTIFY_ACTION_DEVICEQUERYREMOVE = 2,
            CM_NOTIFY_ACTION_DEVICEQUERYREMOVEFAILED = 3,
            CM_NOTIFY_ACTION_DEVICEREMOVEPENDING = 4,
            CM_NOTIFY_ACTION_DEVICEREMOVECOMPLETE = 5,
            CM_NOTIFY_ACTION_DEVICECUSTOMEVENT = 6,
            CM_NOTIFY_ACTION_DEVICEINSTANCEENUMERATED = 7,
            CM_NOTIFY_ACTION_DEVICEINSTANCESTARTED = 8,
            CM_NOTIFY_ACTION_DEVICEINSTANCEREMOVED = 9
        }

        /// <summary>
        /// This structure is for a device interface notification
        /// and is part of the CM_NOTIFY_EVENT_DATA structure.
        /// </summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct CM_NOTIFY_EVENT_DATA_DEVICE_INTERFACE
        {
            public Guid ClassGuid;
            // The symbolic link string is of variable length.
            // This is a placeholder for the first char to calculate the offset.
            // Marshaler will only put the first char here.
            // The actual string starts at this offset in memory.
            // Struct will be padded with extra 2 bytes after this char.
            public char SymbolicLink;
        }

        /// <summary>
        /// Part of the CM_NOTIFY_EVENT_DATA structure (partial).
        /// The member to use is determined by the FilterType in CM_NOTIFY_EVENT_DATA.
        /// </summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct CM_NOTIFY_EVENT_DATA_UNION
        {
            public CM_NOTIFY_EVENT_DATA_DEVICE_INTERFACE DeviceInterface;
        }

        /// <summary>
        /// Event data struct that can be passed to the notification callback function.
        /// Not used directly, since the size of the symbolic link string is variable,
        /// but the struct is useful for calculating offsets of fields.
        /// https://learn.microsoft.com/en-us/windows/win32/api/CfgMgr32/ns-CfgMgr32-cm_notify_event_data
        /// </summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        internal struct CM_NOTIFY_EVENT_DATA
        {
            public CM_NOTIFY_FILTER_TYPE FilterType;
            public uint Reserved;
            public CM_NOTIFY_EVENT_DATA_UNION u;
        }

        /// <summary>
        /// Represents a union of device-related data structures, allowing a single instance to store  one of several
        /// types of device information.
        /// </summary>
        /// <remarks>This structure uses explicit layout to overlay multiple device-related data types in
        /// the same memory space. </remarks>
        [StructLayout(LayoutKind.Explicit)]
        internal struct FilterUnion
        {
            [FieldOffset(0)]
            public DeviceInterfaceData DeviceInterface;

            [FieldOffset(0)]
            public DeviceHandleData DeviceHandle;

            [FieldOffset(0)]
            public DeviceInstanceData DeviceInstance;
        }

        /// <summary>
        /// This structure is for a device interface filter and is part of the CM_NOTIFY_FILTER structure.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct DeviceInterfaceData { public Guid ClassGuid; }

        /// <summary>
        /// This structure is for a device interface filter and is part of the CM_NOTIFY_FILTER structure.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct DeviceHandleData { public IntPtr hTarget; }

        /// <summary>
        /// This structure is for a device interface filter and is part of the CM_NOTIFY_FILTER structure.
        /// </summary>
        /// <remarks>This should be a string marshaled to a char array, 
        /// but reference types are not allowed to mix with non-object types at the same offset.
        /// Char array of fixed size needs an unsafe switch set, not going there.
        /// Since this field is not used in this implementation, keep a simple ptr there
        /// and set the struct size explicitly. The size is crucial for the API call to work:
        /// 200 WCHARs (400 bytes) per CfgMgr32.h </remarks>
        [StructLayout(LayoutKind.Sequential, Size = MAX_DEVICE_ID_LEN * sizeof(char))]
        internal struct DeviceInstanceData
        {
            public IntPtr InstanceId;
        }

        //[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        //internal struct DeviceInstanceData
        //{
        //    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = MAX_DEVICE_ID_LEN)]
        //    public string InstanceId; //<- not allowed in union with other structs
        //}

        /// <summary>
        /// Main filter structure for registering for PnP notifications.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct CM_NOTIFY_FILTER
        {
            public uint cbSize;
            public uint Flags;
            public CM_NOTIFY_FILTER_TYPE FilterType;
            public uint Reserved;
            public FilterUnion u;

            /// <summary>
            /// Creates a <see cref="CM_NOTIFY_FILTER"/> instance configured for monitoring device interface events.
            /// </summary>
            /// <remarks>The returned filter is essential for API calls that require device interface notifications.
            /// If <paramref name="classGuid"/> is <see cref="Guid.Empty"/>, the filter will allow monitoring all
            /// device interface classes. Otherwise, only the class specified by the GUID will be monitored.</remarks>
            /// <param name="classGuid">The GUID of the device interface class to monitor.
            /// Specify <see cref="Guid.Empty"/> to monitor all device interface classes.</param>
            /// <returns>A <see cref="CM_NOTIFY_FILTER"/> instance configured for the specified device interface class.</returns>
            public static CM_NOTIFY_FILTER CreateForDeviceInterface(Guid classGuid)
            {
                return new CM_NOTIFY_FILTER
                {
                    // size is crucial for the API call to succeed.
                    // If filter union is not set correctly, it will fail with ERROR_INVALID_PARAMETER
                    cbSize = (uint)Marshal.SizeOf<CM_NOTIFY_FILTER>(),
                    FilterType = CM_NOTIFY_FILTER_TYPE.CM_NOTIFY_FILTER_TYPE_DEVICEINTERFACE,

                    // Ask for *all* interface classes → set the ALL_INTERFACE_CLASSES flag
                    // and store Guid.Empty. Otherwise request the specific class GUID.
                    Flags = classGuid == Guid.Empty
                        ? (uint)FilterFlags.CM_NOTIFY_FILTER_FLAG_ALL_INTERFACE_CLASSES
                        : (uint)FilterFlags.None,

                    u = new FilterUnion
                    {
                        DeviceInterface = new DeviceInterfaceData
                        {
                            ClassGuid = classGuid
                        }
                    }
                };
            }
        }

        /// <summary>
        /// This is the application's callback function that is called for PnP notification.
        /// </summary>
        /// <param name="hNotify">The notification handle that was returned from CM_Register_Notification.</param>
        /// <param name="context">A pointer to the application's context that was passed to CM_Register_Notification.</param>
        /// <param name="action">The PnP event that triggered the notification.</param>
        /// <param name="pEventData">A pointer to a structure that contains data for the event. 
        /// The structure type depends on the value of Action.</param>
        /// <param name="eventDataSize">The size, in bytes, of the structure pointed to by EventData.
        /// Reflects the actual size of the data returned by the API.</param>
        /// <returns>This function returns a status code. Returning ERROR_SUCCESS is required.</returns>
        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        internal delegate WinError CmNotifyCallback(
            IntPtr hNotify,
            IntPtr context,
            CM_NOTIFY_ACTION action,
            // can't marshal to a struct here since symbolic link string size is variable.
            IntPtr pEventData,
            [In] uint eventDataSize);

        /// <summary>
        /// The CM_Register_Notification function registers an application callback routine 
        /// to be called when a PnP event of the specified type occurs.
        /// </summary>
        /// <param name="pFilter">Pointer to a CM_NOTIFY_FILTER structure. 
        /// The caller must set the cbSize member to the size of the structure.</param>
        /// <param name="pContext">Pointer to a caller-allocated buffer containing 
        /// a context to be passed to the callback routine in pCallback. This can be NULL.</param>
        /// <param name="pCallback">Pointer to the callback routine to be called when the specified PnP event occurs.</param>
        /// <param name="pNotifyContext">Pointer to a location that receives the notification handle.</param>
        /// <returns>If the function succeeds, it returns CR_SUCCESS. 
        /// Otherwise, it returns one of the CR_-prefixed error codes defined in Cfgmgr32.h.</returns>
        [DllImport(CfgMgr32, CharSet = CharSet.Unicode)]
        internal static extern CONFIGRET CM_Register_Notification(
            [In] ref CM_NOTIFY_FILTER pFilter,
            IntPtr pContext,
            CmNotifyCallback pCallback,
            out SafeCmNotificationHandle pNotifyContext);

        /// <summary>
        /// The CM_Unregister_Notification function closes the specified notification handle.
        /// </summary>
        /// <param name="pNotifyContext">The notification handle returned by the CM_Register_Notification function.</param>
        /// <returns>If the function succeeds, it returns CR_SUCCESS. 
        /// Otherwise, it returns one of the CR_-prefixed error codes defined in Cfgmgr32.h.</returns>
        [DllImport(CfgMgr32)]
        internal static extern CONFIGRET CM_Unregister_Notification(IntPtr pNotifyContext);
    }
}
