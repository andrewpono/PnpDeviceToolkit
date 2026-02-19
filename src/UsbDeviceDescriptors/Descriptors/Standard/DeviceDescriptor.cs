using Anp.UsbDeviceDescriptors.Descriptors;
using Anp.UsbDeviceDescriptors.Formatting;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;


namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// USB Device Descriptor (USB 2.0 §9.6.1).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public readonly struct DeviceDescriptor : INameValueProvider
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
        /// USB Specification Release Number in Binary-Coded Decimal (BCD) format (major.minorsub).
        /// </summary>
        [Description("USB Specification Release Number in Binary-Coded Decimal (BCD) format.")]
        public readonly ushort BcdUSB;

        /// <summary>
        /// USB Device Class Code.
        /// </summary>
        [Description("USB Device Class Code.")]
        public readonly UsbClassCode DeviceClass;

        /// <summary>
        /// USB Device Subclass Code.   
        /// </summary>
        [Description("USB Device Subclass Code.")]
        public readonly byte DeviceSubClass;

        /// <summary>
        /// USB Device Protocol Code.
        /// </summary>
        [Description("USB Device Protocol Code.")]
        public readonly byte DeviceProtocol;

        /// <summary>
        /// Maximum Packet Size for Endpoint 0.
        /// </summary>
        [Description("Maximum Packet Size for Endpoint 0.")]
        public readonly byte MaxPacketSize0;

        /// <summary>
        /// Vendor ID assigned by the USB Implementers Forum (USB-IF).
        /// </summary>
        [Description("Vendor ID assigned by the USB-IF.")]
        public readonly ushort IdVendor;

        /// <summary>
        /// Product ID assigned by the manufacturer.
        /// </summary>
        [Description("Product ID assigned by the manufacturer.")]
        public readonly ushort IdProduct;

        /// <summary>
        /// Device Release Number in Binary-Coded Decimal (BCD) format.
        /// </summary>
        [Description("Device Release Number in Binary-Coded Decimal (BCD) format.")]
        public readonly ushort BcdDevice;

        /// <summary>
        /// Index of String Descriptor that describes the manufacturer.
        /// </summary>
        [Description("Index of String Descriptor that describes the manufacturer.")]
        public readonly byte IManufacturer;

        /// <summary>
        /// Index of String Descriptor that describes the product.
        /// </summary>
        [Description("Index of String Descriptor that describes the product.")]
        public readonly byte IProduct;

        /// <summary>
        /// Index of String Descriptor that describes the device serial number.
        /// </summary>
        [Description("Index of String Descriptor that describes the device serial number.")]
        public readonly byte ISerialNumber;

        /// <summary>
        /// Number of possible configurations for the device.
        /// </summary>
        [Description("Number of possible configurations for the device.")]
        public readonly byte NumConfigurations;

        //////////////////////////////////////////////////////////////////
        // These are not part of the USB descriptor. Struct metadata only.
        //////////////////////////////////////////////////////////////////

        /// <summary>
        /// Returns a string that represents the current object.
        /// </summary>
        /// <returns>A string that represents the current object.</returns>
        public override string ToString() => this.ToJoinedString();

        /// <summary>
        /// Returns a string representation of the object with each name-value pair joined by the specified separator
        /// and each field separated by the specified delimiter.
        /// </summary>
        /// <param name="nameValueSeparator">The string to use between each name and value pair.</param>
        /// <param name="fieldSeparator">The string to use to separate each field in the output.</param>
        /// <returns>A string that contains the joined name-value pairs separated by the specified delimiters.</returns>
        public string ToString(string nameValueSeparator, string fieldSeparator)
            => this.ToJoinedString(nameValueSeparator, fieldSeparator);

        IEnumerable<KeyValuePair<string, string>> INameValueProvider.GetNameValuePairs()
        {
            yield return new KeyValuePair<string, string>(nameof(Length), Length.ToString());
            yield return new KeyValuePair<string, string>(nameof(DescriptorType), DescriptorType.ToString());
            yield return new KeyValuePair<string, string>(nameof(BcdUSB), BcdToString(BcdUSB));
            yield return new KeyValuePair<string, string>(nameof(DeviceClass), DeviceClass.ToString());
            yield return new KeyValuePair<string, string>(nameof(DeviceSubClass), DeviceSubClass.ToString());
            yield return new KeyValuePair<string, string>(nameof(DeviceProtocol), DeviceProtocol.ToString());
            yield return new KeyValuePair<string, string>(nameof(MaxPacketSize0), MaxPacketSize0.ToString());
            yield return new KeyValuePair<string, string>(nameof(IdVendor), $"0x{IdVendor:X4}");
            yield return new KeyValuePair<string, string>(nameof(IdProduct), $"0x{IdProduct:X4}");
            yield return new KeyValuePair<string, string>(nameof(BcdDevice), BcdToString(BcdDevice));
            yield return new KeyValuePair<string, string>(nameof(IManufacturer), IManufacturer.ToString());
            yield return new KeyValuePair<string, string>(nameof(IProduct), IProduct.ToString());
            yield return new KeyValuePair<string, string>(nameof(ISerialNumber), ISerialNumber.ToString());
            yield return new KeyValuePair<string, string>(nameof(NumConfigurations), NumConfigurations.ToString());
        }

        private static string BcdToString(ushort bcd)
        {
            int major = (bcd >> 8) & 0xFF;
            int minor = (bcd >> 4) & 0x0F;
            int sub = bcd & 0x0F;

            // If any nibble is not valid BCD, fall back to hex for the affected part.
            bool majorInvalid = (major >> 4) > 9 || (major & 0x0F) > 9;
            bool minorSubInvalid = (minor > 9) || (sub > 9);
            string majorStr = majorInvalid ? $"{major:X2}" : $"{(major >> 4) * 10 + (major & 0x0F)}";
            string minorSubStr = minorSubInvalid ? $"{minor:X1}{sub:X1}" : $"{minor}{sub}";
            return $"{majorStr}.{minorSubStr}";
        }
    }
}
