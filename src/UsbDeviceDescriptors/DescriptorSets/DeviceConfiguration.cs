using Anp.UsbDeviceDescriptors.Descriptors;
using Anp.UsbDeviceDescriptors.Formatting;
using System.Collections.Generic;


namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// Represents a USB device configuration, including its configuration descriptor and associated interfaces.
    /// </summary>
    public sealed class DeviceConfiguration : INameValueProvider
    {
        /// <summary>
        /// USB Device Configuration, which contains the configuration descriptor and interfaces.
        /// </summary>
        /// <param name="configurationDescriptor">USB Configuration Descriptor.</param>
        internal DeviceConfiguration(ConfigurationDescriptor configurationDescriptor)
            => ConfigurationDescriptor = configurationDescriptor;

        private readonly List<DeviceInterface> interfaces = new List<DeviceInterface>();
        private readonly List<RawDescriptor> rawDescriptors = new List<RawDescriptor>();

        /// <summary>
        /// Human‑readable string from iConfiguration string descriptor, if available, otherwise null.
        /// Describes the configuration.
        /// </summary>
        public string ConfigurationString { get; internal set; }

        /// <summary>
        /// Gets the descriptor that defines the current configuration settings.
        /// </summary>
        public ConfigurationDescriptor ConfigurationDescriptor { get; }

        /// <summary>
        /// Gets the collection of interfaces associated with the device.
        /// </summary>
        public IReadOnlyList<DeviceInterface> Interfaces => interfaces;

        /// <summary>
        /// Gets the collection of raw descriptors associated with this instance.
        /// </summary>
        public IReadOnlyList<RawDescriptor> RawDescriptors => rawDescriptors;

        // internal mutators; public collections are read‑only.
        internal void AddInterface(DeviceInterface iface) => interfaces.Add(iface);
        internal void AddRawDescriptor(RawDescriptor rawDescriptor) => rawDescriptors.Add(rawDescriptor);

        /// <summary>
        /// Returns an enumerable collection of name/value pairs representing the current configuration settings.
        /// </summary>
        /// <returns>An enumerable collection of key/value pairs, where each key is the name of a configuration property and each
        /// value is its string representation. The collection is empty if there are no configuration values set.</returns>
        public IEnumerable<KeyValuePair<string, string>> GetNameValuePairs()
        {
            if (ConfigurationString != null) // empty string is legal.
                yield return new KeyValuePair<string, string>(nameof(ConfigurationString), $"\"{ConfigurationString}\"");
        }

        /// <summary>
        /// Returns a string that represents the current object, including its descriptor information.
        /// </summary>
        /// <returns>A string representation of the object that includes formatted descriptor details.</returns>
        public override string ToString()
        {
            return DescriptorsFormatter.Format(this);
        }
    }
}
