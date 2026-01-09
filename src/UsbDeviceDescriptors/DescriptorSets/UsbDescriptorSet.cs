using Anp.UsbDeviceDescriptors.Descriptors;
using Anp.UsbDeviceDescriptors.Formatting;
using System.Collections.Generic;
using System.Linq;


namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// Represents a set of USB descriptors that define the structure and characteristics of a USB device.
    /// Most standard USB descriptors are parsed, the rest are available as raw descriptor 
    /// with type and length parsed.
    /// </summary>
    /// <remarks>This class provides access to various USB descriptors, including device, configuration,
    /// interface, and endpoint descriptors. It also includes additional information such as manufacturer,
    /// product, and serial number strings, if available. This class is designed to facilitate the
    /// hierarchical navigation of USB descriptors and to provide a structured representation of a
    /// USB device's configuration.
    /// </remarks>
    public sealed class UsbDescriptorSet : INameValueProvider
    {
        /// <summary>
        /// A collection of USB descriptors that represent the structure of a USB device.
        /// </summary>
        /// <param name="deviceDescriptor">USB Device Descriptor.</param>
        internal UsbDescriptorSet(DeviceDescriptor deviceDescriptor)
            => DeviceDescriptor = deviceDescriptor;

        private readonly List<DeviceConfiguration> configurations = new List<DeviceConfiguration>();

        /// <summary>
        /// Human‑readable string from iManufacturer string descriptor, if available, otherwise null.
        /// </summary>
        public string ManufacturerString { get; internal set; }

        /// <summary>
        /// Human‑readable string from iProduct string descriptor, if available, otherwise null.
        /// </summary>
        public string ProductString { get; internal set; }

        /// <summary>
        /// Human‑readable string from iSerialNumber string descriptor, if available, otherwise null.
        /// </summary>
        public string SerialNumberString { get; internal set; }

        /// <summary>
        /// Only one device descriptor per device.
        /// </summary>
        public DeviceDescriptor DeviceDescriptor { get; }

        /// <summary>
        /// Gets the collection of device configurations associated with this instance.
        /// </summary>
        public IReadOnlyList<DeviceConfiguration> Configurations => configurations;

        /// <summary>
        /// Hierarchical navigation helper to get all interfaces.
        /// </summary>
        public IEnumerable<InterfaceDescriptor> InterfaceDescriptors =>
                configurations.SelectMany(c => c.Interfaces)
                .Select(i => i.InterfaceDescriptor);

        /// <summary>
        /// Hierarchical navigation helper to get all endpoints.
        /// </summary>
        public IEnumerable<EndpointDescriptor> EndpointDescriptors =>
                configurations.SelectMany(c => c.Interfaces)
                .SelectMany(i => i.EndpointDescriptors);

        // internal mutator; public collection is read‑only.
        internal void AddConfiguration(DeviceConfiguration cfg) => configurations.Add(cfg);

        /// <summary>
        /// Returns an enumerable collection of name/value pairs representing non-null string properties of the device
        /// descriptor.
        /// </summary>
        /// <remarks>The returned collection includes entries for ManufacturerString, ProductString, and
        /// SerialNumberString if their values are not null. Empty strings are considered valid values and will be
        /// included.</remarks>
        /// <returns>An enumerable collection of key/value pairs, where each key is the property name and each value is the
        /// corresponding string value, quoted. Only properties with non-null values are included.</returns>
        public IEnumerable<KeyValuePair<string, string>> GetNameValuePairs()
        {
            if (ManufacturerString != null) // empty strings are legal.
                yield return new KeyValuePair<string, string>(nameof(ManufacturerString), $"\"{ManufacturerString}\"");
            if (ProductString != null)
                yield return new KeyValuePair<string, string>(nameof(ProductString), $"\"{ProductString}\"");
            if (SerialNumberString != null)
                yield return new KeyValuePair<string, string>(nameof(SerialNumberString), $"\"{SerialNumberString}\"");
        }

        /// <summary>
        /// Returns a string that represents the current object, including its descriptor information.
        /// </summary>
        /// <returns>A string representation of the object that includes its descriptors.</returns>
        public override string ToString()
        {
            return DescriptorsFormatter.Format(this);
        }
    }
}
