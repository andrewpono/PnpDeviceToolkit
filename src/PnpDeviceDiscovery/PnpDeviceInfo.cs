using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;


namespace Anp.PnpDeviceDiscovery
{
    /// <summary>
    /// Represents detailed information about a Plug and Play (PnP) device interface, including identification,
    /// descriptive, and connection properties. DTO.
    /// </summary>
    /// <remarks>Instances of this class provide a snapshot of device properties as reported by the operating
    /// system at the time of enumeration. Property values may be null if the corresponding information is not available
    /// for a particular device or device class. The class is intended for use in device enumeration, monitoring, or
    /// diagnostics scenarios, and is typically constructed by a factory or device discovery API. Properties such as
    /// VendorId, ProductId, and BusAddress are primarily relevant for USB and similar hardware devices. The DevicePath
    /// property can change if the device is unplugged and replugged, while InstanceId remains stable across
    /// re-enumerations.</remarks>
    [DebuggerDisplay("{DisplayName ?? Description ?? DevicePath}")]
    public sealed class PnpDeviceInfo
    {
        // DTO is mutable within the assembly. Simplifies population of properties by the factory.

        // Hide default constructor to make sure only the factory can create instances.
        internal PnpDeviceInfo(string devicePath)
        {
            DevicePath = devicePath ?? string.Empty;
        }

        /// <summary>
        /// Display Name property of the device node.
        /// Win32 API typically returns <see cref="FriendlyName"/> if not empty, otherwise <see cref="Description"/>, null on N/A.
        /// </summary>
        public string DisplayName { get; internal set; }

        /// <summary>
        /// Friendly Name property of the device node.
        /// Null if N/A (often).
        /// </summary>
        public string FriendlyName { get; internal set; }

        /// <summary>
        /// Description property of the device node.
        /// Null if N/A (rare).
        /// </summary>
        public string Description { get; internal set; }

        /// <summary>
        /// Manufacturer property of the device node.
        /// Null if N/A.
        /// </summary>
        public string Manufacturer { get; internal set; }

        /// <summary>
        /// Vendor ID of the USB device, parsed from the hardware.
        /// Null if N/A.
        /// </summary>
        public ushort? VendorId { get; internal set; }

        /// <summary>
        /// Product ID of the USB device, parsed from the hardware.
        /// Null if N/A.
        /// </summary>
        public ushort? ProductId { get; internal set; }

        /// <summary>
        /// Device presence. Null if N/A.
        /// </summary>
        public bool? IsPresent { get; internal set; }

        /// <summary>
        /// Port Name property of the device node or parsed from Friendly name. 
        /// Available for COM/LPT ports only. Null if N/A.
        /// </summary>
        public string PortName { get; internal set; }

        /// <summary>
        /// Device setup class name. Null if N/A.
        /// </summary>
        public string SetupClassName { get; internal set; }

        /// <summary>
        /// Device interface enumerator name. Null if N/A.
        /// </summary>
        public string EnumeratorName { get; internal set; }

        /// <summary>
        /// Device service name. Null if N/A.
        /// </summary>
        public string ServiceName { get; internal set; }

        /// <summary>
        /// Device location. May not be available for some device classes.
        /// Null if N/A.
        /// </summary>
        public string Location { get; internal set; }

        /// <summary>
        /// Bus Address of the device (bus dependent). Null if N/A.
        /// For USB devices this is a bus port number.
        /// Useful for getting USB descriptors or building a device tree.
        /// </summary>
        public uint? BusAddress { get; internal set; }

        /// <summary>
        /// Unique device path (symbolic link).
        /// Used to open a file for communicating with the device.
        /// Can change across re‑enumerations (e.g., unplug/replug).
        /// </summary>
        public string DevicePath { get; internal set; }

        /// <summary>
        /// Unique hardware instance ID of the device. Usually included in the device path.
        /// Stable across re‑enumerations. Null if N/A.
        /// </summary>
        public string InstanceId { get; internal set; }

        /// <summary>
        /// Device interface class GUID. Null if N/A. Usually included in the device path.
        /// Used for enumerating or monitoring devices of a specific class.
        /// </summary>
        public Guid? InterfaceClassGuid { get; internal set; }

        /// <summary>
        /// Latest device power state.
        /// </summary>
        public DevicePowerState PowerState { get; internal set; } = DevicePowerState.Unspecified;

        /// <summary>
        /// Unique hardware instance ID of the parent device. Null if N/A.
        /// Useful for getting USB descriptors or building a device tree.
        /// </summary>
        public string ParentInstanceId { get; internal set; }

        /// <summary>
        /// Display name of the parent device. Null if N/A.
        /// Useful for building a device tree.
        /// </summary>
        public string ParentDisplayName { get; internal set; }

        /// <summary>
        /// Returns a string that represents the current object, including the names and values of all public
        /// properties.
        /// </summary>
        /// <remarks>This method uses reflection to enumerate all public properties of the object's type.
        /// Property values of type <see cref="System.UInt16"/> are displayed in hexadecimal format.</remarks>
        /// <returns>A string containing the names and values of all public properties of the object. 
        /// For properties of type <see cref="System.UInt16"/>, the value is formatted as a hexadecimal string.</returns>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();

            foreach (var prop in CachedProperties)
            {
                var value = prop.GetValue(this);
                // handle vid/pid as hex strings
                if (value is ushort ushortValue)
                {
                    value = $"0x{ushortValue:X4}";
                }

                sb.Append(prop.Name)
                  .Append(": ")
                  .Append(value)
                  .AppendLine();
            }

            return sb.ToString().TrimEnd();
        }

        // Sealed type => cache once for PnpDeviceInfo; no per-Type dictionary needed.
        private static readonly PropertyInfo[] CachedProperties =
            typeof(PnpDeviceInfo)
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                // Stable output order (reflection order is not guaranteed).
                .OrderBy(p => p.MetadataToken)
                .ToArray();

        /*
        https://web.archive.org/web/20100109085245/http://msdn.microsoft.com/en-us/library/dd852021.aspx
        BusAddress
        Specifies an address indicating where the device is located on its underlying bus.
        The interpretation of this number is bus-specific. 
        If the address is unknown or the bus driver does not support an address, 
        the bus driver leaves this member at its default value of 0xFFFFFFFF.
        The following list describes the information certain bus drivers store in the BusAddress field for their child devices:
        1394
            Does not supply an address because the addresses are volatile. Defaults to 0xFFFFFFFF. 
        EISA
            Slot Number (0-F).
        IDE
            For an IDE device, the address contains the target ID and LUN. For an IDE channel, 
                the address is zero or one (0 = primary channel and 1 = secondary channel).
        ISApnp
            Does not supply an address. Defaults to 0xFFFFFFFF.
        PC Card (PCMCIA)
            The socket number (typically 0x00 or 0x40).
        PCI
            The device number in the high word and the function number in the low word.
        SCSI
            The target ID.
        USB
            The port number. 
        */
    }
}
