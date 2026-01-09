using Anp.UsbDeviceDescriptors.Descriptors;
using Anp.UsbDeviceDescriptors.Formatting;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;


namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// USB Endpoint Descriptor (USB 2.0 §9.6.6).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public readonly struct EndpointDescriptor : INameValueProvider
    {
        /// <summary>
        /// Size of USB Descriptor in Bytes.
        /// </summary>
        [Description("Size of USB Descriptor in Bytes")]
        public readonly byte Length;

        /// <summary>
        /// USB Descriptor Type.
        /// </summary>
        [Description("USB Descriptor Type.")]
        public readonly UsbDescriptorType DescriptorType;

        /// <summary>
        /// The address of the endpoint on the USB device described by this descriptor.
        /// </summary>
        [Description("The address of the endpoint on the USB device described by this descriptor.")]
        public readonly byte EndpointAddress;

        /// <summary>
        /// The attributes of the endpoint, including transfer type, sync and usage.
        /// </summary>
        [Description("The endpoint attributes, including transfer type, sync and usage.")]
        public readonly byte BmAttributes;

        /// <summary>
        /// Maximum packet size of this endpoint.
        /// </summary>
        [Description("Maximum packet size of this endpoint.")]
        public readonly ushort MaxPacketSize;

        /// <summary>
        /// Interval for polling endpoint for data transfers. 
        /// Expressed in frames or micro-frames depending on the operating speed (1ms, or 125μs units).
        /// </summary>
        [Description("Interval for polling endpoint for data transfers. " +
            "Expressed in frames or micro-frames depending on the operating speed (1ms, or 125μs units).")]
        public readonly byte Interval;

        //////////////////////////////////////////////////////////////////
        // These are not part of the USB descriptor. Struct metadata only.
        //////////////////////////////////////////////////////////////////

        /// <summary>
        /// Gets the transfer type for the USB endpoint.
        /// Convenience property derived from <see cref="BmAttributes"/>.
        /// </summary>
        public UsbTransferType TransferType => (UsbTransferType)(BmAttributes & 0x03);

        /// <summary>
        /// Gets the synchronization type for the USB isochronous endpoint.
        /// Convenience property derived from <see cref="BmAttributes"/>.
        /// </summary>
        public UsbIsochronousSync SynchronizationType => (UsbIsochronousSync)((BmAttributes >> 2) & 0x03);

        /// <summary>
        /// Gets the type of isochronous usage for the USB endpoint.
        /// Convenience property derived from <see cref="BmAttributes"/>.
        /// </summary>
        public UsbIsochronousUsage UsageType => (UsbIsochronousUsage)((BmAttributes >> 4) & 0x03);

        /// <summary>
        /// Gets the endpoint number extracted from the endpoint address.
        /// Convenience property derived from <see cref="EndpointAddress"/>.
        /// </summary>
        public byte EndpointNumber => (byte)(EndpointAddress & 0x0F);

        /// <summary>
        /// Gets the direction of the USB endpoint.
        /// Convenience property derived from <see cref="EndpointAddress"/>.
        /// </summary>
        public UsbEndpointDirection Direction => (UsbEndpointDirection)((EndpointAddress >> 7) & 0x01);

        /// <summary>
        /// Returns a string that represents the current object.
        /// </summary>
        /// <returns>A string representation of the current object.</returns>
        public override string ToString() => this.ToJoinedString();

        /// <summary>
        /// Returns a string representation of the object with custom separators between names and values, and between
        /// fields.
        /// </summary>
        /// <param name="nameValueSeparator">The string to use as a separator between each name and its corresponding value.</param>
        /// <param name="fieldSeparator">The string to use as a separator between individual fields in the output.</param>
        /// <returns>A string that represents the object, with names and values separated by <paramref
        /// name="nameValueSeparator"/> and fields separated by <paramref name="fieldSeparator"/>.</returns>
        public string ToString(string nameValueSeparator, string fieldSeparator)
            => this.ToJoinedString(nameValueSeparator, fieldSeparator);

        IEnumerable<KeyValuePair<string, string>> INameValueProvider.GetNameValuePairs()
        {
            yield return new KeyValuePair<string, string>(nameof(Length), Length.ToString());
            yield return new KeyValuePair<string, string>(nameof(DescriptorType), DescriptorType.ToString());
            yield return new KeyValuePair<string, string>(nameof(EndpointAddress), $"0x{EndpointAddress:X2}");
            yield return new KeyValuePair<string, string>(nameof(BmAttributes), $"0x{BmAttributes:X2}");
            yield return new KeyValuePair<string, string>(nameof(MaxPacketSize), MaxPacketSize.ToString());
            yield return new KeyValuePair<string, string>(nameof(Interval), Interval.ToString());
        }
    }
}
