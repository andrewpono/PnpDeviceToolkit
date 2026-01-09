using Anp.UsbDeviceDescriptors.Descriptors;
using Anp.UsbDeviceDescriptors.Formatting;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;


namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// USB Interface Descriptor (USB 2.0 §9.6.5).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public readonly struct InterfaceDescriptor : INameValueProvider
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
        /// USB Interface Number.
        /// </summary>
        [Description("USB Interface Number.")]
        public readonly byte InterfaceNumber;

        /// <summary>
        /// USB Alternate Setting Number for this interface.
        /// </summary>
        [Description("USB Alternate Setting Number for this interface.")]
        public readonly byte AlternateSetting;

        /// <summary>
        /// Number of endpoints used by this interface (excluding endpoint 0).
        /// </summary>
        [Description("Number of endpoints used by this interface (excluding endpoint 0).")]
        public readonly byte NumEndpoints;

        /// <summary>
        /// USB Interface Class Code.
        /// </summary>
        [Description("USB Interface Class Code.")]
        public readonly UsbClassCode InterfaceClass;

        /// <summary>
        /// USB Interface Subclass Code.
        /// </summary>
        [Description("USB Interface Subclass Code.")]
        public readonly byte InterfaceSubClass;

        /// <summary>
        /// USB Interface Protocol Code.
        /// </summary>
        [Description("USB Interface Protocol Code.")]
        public readonly byte InterfaceProtocol;

        /// <summary>
        /// Index of String Descriptor that describes this interface.
        /// </summary>
        [Description("Index of String Descriptor that describes this interface.")]
        public readonly byte IInterface;

        //////////////////////////////////////////////////////////////////
        // These are not part of the USB descriptor. Struct metadata only.
        //////////////////////////////////////////////////////////////////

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
            yield return new KeyValuePair<string, string>(nameof(InterfaceNumber), InterfaceNumber.ToString());
            yield return new KeyValuePair<string, string>(nameof(AlternateSetting), AlternateSetting.ToString());
            yield return new KeyValuePair<string, string>(nameof(NumEndpoints), NumEndpoints.ToString());
            yield return new KeyValuePair<string, string>(nameof(InterfaceClass), InterfaceClass.ToString());
            yield return new KeyValuePair<string, string>(nameof(InterfaceSubClass), InterfaceSubClass.ToString());
            yield return new KeyValuePair<string, string>(nameof(InterfaceProtocol), InterfaceProtocol.ToString());
            yield return new KeyValuePair<string, string>(nameof(IInterface), IInterface.ToString());
        }
    }
}
