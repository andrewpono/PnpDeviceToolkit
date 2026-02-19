using Anp.PnpDeviceDiscovery.Parsing;
using System;
using System.Runtime.InteropServices;
using static Anp.PnpDeviceDiscovery.Interop.NativeMethods;


namespace Anp.PnpDeviceDiscovery
{
    internal static class PnpDeviceInfoFactory
    {
        // Cache offset of the PD_MostRecentPowerState field within the CM_POWER_DATA structure.
        private static readonly int powerStateOffset =
            Marshal.OffsetOf(typeof(CM_POWER_DATA), nameof(CM_POWER_DATA.PD_MostRecentPowerState)).ToInt32();

        /// <summary>
        /// Create a <see cref="PnpDeviceInfo"/> for the specified device interface symbolic link.
        /// </summary>
        internal static PnpDeviceInfo Create(string devicePath)
        {
            var devInfo = new PnpDeviceInfo(devicePath);

            // no point continuing if no device path
            if (string.IsNullOrWhiteSpace(devInfo.DevicePath))
                return devInfo;

            // Try to parse VID/PID from the device path. No API call for these.
            (devInfo.VendorId, devInfo.ProductId) = DevicePathParser.GetVidPidOrNull(devicePath);

            // Populate what we can from the device interface instance itself.
            //https://learn.microsoft.com/en-us/windows-hardware/drivers/install/porting-from-setupapi-to-CfgMgr32

            // Device interface class GUID, should always be available.
            // While it is a part of the device path, try to get it from the API to be sure.
            // When enumerating all interface classes, this is the only way to know which class
            // the device interface belongs to.
            devInfo.InterfaceClassGuid = CmPropertyReader.GetInterfacePropertyOrDefault<Guid?>(
                devInfo.DevicePath, DEVPKEY_DeviceInterface_ClassGuid);

            // fallback parsing is unreliable for devices like storage and printer, so only use API call.
            devInfo.InstanceId = CmPropertyReader.GetInterfacePropertyOrDefault<string>(
                devInfo.DevicePath, DEVPKEY_Device_InstanceId);

            // For development, enumerate all property keys on the interface instance.
            //Diagnostics.PropertyKeyDumper.PrintInterfacePropertyKeys(devInfo.DevicePath);

            if (string.IsNullOrWhiteSpace(devInfo.InstanceId))
                return devInfo;

            // Very few properties are available from the interface itself.
            // Resolve instance id to DEVINST pointer (just an internal index)
            // and get the rest of the properties from the devnode.
            if (!CmDevNodeLocator.TryLocateDevInst(devInfo.InstanceId, out uint devInst))
                return devInfo; // device node could not be located

            // Populate the majority of properties from the devnode. Will not throw
            PopulateFromDevNodeOrDefault(devInfo, devInst);

            // Did not get from the property, parse Interface Class Guid from the device path.
            if (devInfo.InterfaceClassGuid == null || devInfo.InterfaceClassGuid == Guid.Empty)
                devInfo.InterfaceClassGuid = DevicePathParser.GetClassGuidOrNull(devInfo.DevicePath);

            // Port name (COMx/LPTx) - try interface property first, then fall back to parsing device name.
            // Available for setup class "Ports" only. Setup class should be populated by now.
            if (devInfo.SetupClassName?.IndexOf("Ports", StringComparison.OrdinalIgnoreCase) == 0)
            {
                // Interface property not available for raw USB instance, only for the actual port instance.
                devInfo.PortName = CmPropertyReader.GetInterfacePropertyOrDefault<string>(devInfo.DevicePath,
                    DEVPKEY_DeviceInterface_Serial_PortName);
                // DisplayName property is usually populated from FriendlyName if it exists.
                if (string.IsNullOrWhiteSpace(devInfo.PortName))
                    devInfo.PortName = FriendlyNameParser.GetPortNameOrNull(devInfo.DisplayName);
            }

            return devInfo;
        }

        // Populate device info from the DevNode (devInst) - most properties are here.
        private static void PopulateFromDevNodeOrDefault(PnpDeviceInfo devInfo, uint devInst)
        {
            // For development, enumerate all property keys on the devnode.
            //Diagnostics.PropertyKeyDumper.PrintDevNodePropertyKeys(devInst);

            // Presence status, mostly available.
            devInfo.IsPresent = CmPropertyReader.GetDevNodePropertyOrDefault<bool?>(devInst, DEVPKEY_Device_IsPresent);

            // Display name, Friendly name if available, otherwise Description.
            devInfo.DisplayName = CmPropertyReader.GetDevNodePropertyOrDefault<string>(devInst, DEVPKEY_NAME);

            // Friendly name, often unavailable.
            devInfo.FriendlyName = CmPropertyReader.GetDevNodePropertyOrDefault<string>(devInst, DEVPKEY_Device_FriendlyName);

            // Description, mostly available.
            devInfo.Description = CmPropertyReader.GetDevNodePropertyOrDefault<string>(devInst, DEVPKEY_Device_DeviceDesc);

            // Manufacturer, mostly available.
            devInfo.Manufacturer = CmPropertyReader.GetDevNodePropertyOrDefault<string>(devInst, DEVPKEY_Device_Manufacturer);

            // Other string props
            devInfo.SetupClassName = CmPropertyReader.GetDevNodePropertyOrDefault<string>(devInst, DEVPKEY_Device_Class);
            devInfo.EnumeratorName = CmPropertyReader.GetDevNodePropertyOrDefault<string>(devInst, DEVPKEY_Device_EnumeratorName);
            devInfo.ServiceName = CmPropertyReader.GetDevNodePropertyOrDefault<string>(devInst, DEVPKEY_Device_Service);
            devInfo.Location = CmPropertyReader.GetDevNodePropertyOrDefault<string>(devInst, DEVPKEY_Device_LocationInfo);

            // Bus address (USB port number etc.)
            devInfo.BusAddress = CmPropertyReader.GetDevNodePropertyOrDefault<uint?>(devInst, DEVPKEY_Device_Address);

            // Power state, mostly available for present devices.
            var powerData = CmPropertyReader.GetDevNodePropertyOrDefault<byte[]>(devInst, DEVPKEY_Device_PowerData);
            // avoid marshaling to struct as we only need one field.
            // If int is not in the enumeration, raw value will be returned.
            devInfo.PowerState = powerData?.Length >= (powerStateOffset + sizeof(int))
                ? (DevicePowerState)BitConverter.ToInt32(powerData, powerStateOffset)
                : DevicePowerState.Unspecified;

            // Parent device info. Useful for getting the USB device descriptors or building a device tree.
            devInfo.ParentInstanceId = CmPropertyReader.GetDevNodePropertyOrDefault<string>(devInst, DEVPKEY_Device_Parent);
            // For display purposes, get the parent device name.
            if (CmDevNodeLocator.TryLocateDevInst(devInfo.ParentInstanceId, out uint parentDevInst))
            {
                devInfo.ParentDisplayName = CmPropertyReader.GetDevNodePropertyOrDefault<string>(parentDevInst, DEVPKEY_NAME);
            }
        }
    }
}
