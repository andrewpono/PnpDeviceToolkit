using Anp.UsbDeviceDescriptors.Descriptors;
using Anp.UsbDeviceDescriptors.Formatting;
using System.Collections.Generic;


namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// Represents a USB device interface, containing the interface descriptor 
    /// and associated endpoint and raw descriptors.
    /// </summary>
    public sealed class DeviceInterface : INameValueProvider
    {
        /// <summary>
        /// Device Interface, which contains the interface descriptor and associated endpoints.
        /// </summary>
        /// <param name="interfaceDescriptor">USB Interface Descriptor.</param>
        internal DeviceInterface(InterfaceDescriptor interfaceDescriptor)
            => InterfaceDescriptor = interfaceDescriptor;

        private readonly List<EndpointDescriptor> endpointDescriptors = new List<EndpointDescriptor>();
        private readonly List<RawDescriptor> rawDescriptors = new List<RawDescriptor>();

        /// <summary>
        /// Human‑readable string from iInterface string descriptor, if available, otherwise null.
        /// Describes the interface.
        /// </summary>
        public string InterfaceString { get; internal set; }

        /// <summary>
        /// Gets the descriptor that provides metadata about the USB interface associated with this instance.
        /// </summary>
        public InterfaceDescriptor InterfaceDescriptor { get; }

        /// <summary>
        /// Gets a read-only list of endpoint descriptors associated with the current instance.
        /// </summary>
        public IReadOnlyList<EndpointDescriptor> EndpointDescriptors => endpointDescriptors;

        /// <summary>
        /// Gets the collection of raw descriptors associated with this instance.
        /// </summary>
        public IReadOnlyList<RawDescriptor> RawDescriptors => rawDescriptors;

        // internal mutators; public collections are read‑only.
        internal void AddEndpointDescriptor(EndpointDescriptor epDescriptor) => endpointDescriptors.Add(epDescriptor);
        internal void AddRawDescriptor(RawDescriptor rawDescriptor) => rawDescriptors.Add(rawDescriptor);

        /// <summary>
        /// Returns an enumerable collection of name/value pairs representing the non-null properties of the object.
        /// </summary>
        /// <returns>An enumerable collection of key/value pairs, where each key is the property name and each value is the
        /// string representation of the property's value. The collection is empty if there are no non-null properties.</returns>
        public IEnumerable<KeyValuePair<string, string>> GetNameValuePairs()
        {
            if (InterfaceString != null) // empty string is legal.
                yield return new KeyValuePair<string, string>(nameof(InterfaceString), $"\"{InterfaceString}\"");
        }

        /// <summary>
        /// Returns a string that represents the current object.
        /// </summary>
        /// <returns>A string representation of the current object.</returns>
        public override string ToString()
        {
            return DescriptorsFormatter.Format(this);
        }
    }
}
