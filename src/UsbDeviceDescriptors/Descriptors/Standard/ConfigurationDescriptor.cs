using Anp.UsbDeviceDescriptors.Descriptors;
using Anp.UsbDeviceDescriptors.Formatting;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;


namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// USB Configuration Descriptor (USB 2.0 §9.6.3).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public readonly struct ConfigurationDescriptor : INameValueProvider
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
        /// Total length of this configuration descriptor and all sub-descriptors in bytes.
        /// </summary>
        [Description("Total length of this configuration descriptor and all sub-descriptors in bytes.")]
        public readonly ushort TotalLength;

        /// <summary>
        /// Number of interfaces in this configuration.
        /// </summary>
        [Description("Number of interfaces in this configuration.")]
        public readonly byte NumInterfaces;

        /// <summary>
        /// Value used to select this configuration when the device is set to a specific configuration.
        /// </summary>
        [Description("Value used to select this configuration when the device is set to a specific configuration.")]
        public readonly byte ConfigurationValue;

        /// <summary>
        /// Index of String Descriptor that describes this configuration.
        /// </summary>
        [Description("Index of String Descriptor that describes this configuration.")]
        public readonly byte IConfiguration;

        /// <summary>
        /// Configuration attributes (USB 2.0 §9.6.3).
        /// </summary>
        [Description("Configuration attributes.")]
        public readonly UsbConfiguration BmAttributes;

        /// <summary>
        /// Maximum power consumption of this configuration when the device is bus powered, in 2 mA units.
        /// </summary>
        [Description("Maximum power consumption of this configuration when the device is bus powered, in 2 mA units.")]
        public readonly byte MaxPower;

        //////////////////////////////////////////////////////////////////
        // These are not part of the USB descriptor. Struct metadata only.
        //////////////////////////////////////////////////////////////////

        /// <summary>
        /// Returns a string that represents the current object.
        /// </summary>
        /// <returns>A string that represents the current object.</returns>
        public override string ToString() => this.ToJoinedString();

        /// <summary>
        /// Returns a string representation of the object with each field joined by the specified separators.
        /// </summary>
        /// <param name="nameValueSeparator">The string to use between each field name and its corresponding value.</param>
        /// <param name="fieldSeparator">The string to use to separate each field-value pair in the output.</param>
        /// <returns>A string that contains the object's fields and values, joined using the specified separators.</returns>
        public string ToString(string nameValueSeparator, string fieldSeparator)
            => this.ToJoinedString(nameValueSeparator, fieldSeparator);

        IEnumerable<KeyValuePair<string, string>> INameValueProvider.GetNameValuePairs()
        {
            yield return new KeyValuePair<string, string>(nameof(Length), Length.ToString());
            yield return new KeyValuePair<string, string>(nameof(DescriptorType), DescriptorType.ToString());
            yield return new KeyValuePair<string, string>(nameof(TotalLength), TotalLength.ToString());
            yield return new KeyValuePair<string, string>(nameof(NumInterfaces), NumInterfaces.ToString());
            yield return new KeyValuePair<string, string>(nameof(ConfigurationValue), ConfigurationValue.ToString());
            yield return new KeyValuePair<string, string>(nameof(IConfiguration), IConfiguration.ToString());
            yield return new KeyValuePair<string, string>(nameof(BmAttributes), BmAttributes.ToString());
            yield return new KeyValuePair<string, string>(nameof(MaxPower), MaxPower.ToString());
        }
    }
}
