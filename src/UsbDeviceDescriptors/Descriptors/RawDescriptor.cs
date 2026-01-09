using Anp.UsbDeviceDescriptors.Descriptors;
using Anp.UsbDeviceDescriptors.Formatting;
using System;
using System.Collections.Generic;
using System.ComponentModel;


namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// Raw (unknown) descriptor for which descriptor type is not provided by this library.
    /// Use raw data and parse it externally if needed.
    /// </summary>
    public readonly struct RawDescriptor : INameValueProvider
    {
        private readonly byte[] rawData;

        /// <summary>
        /// Initializes a new instance of the <see cref="RawDescriptor"/> class with the specified raw data.
        /// </summary>
        /// <param name="rawData">The byte array containing the raw descriptor data. 
        /// Must not be null and must contain at least the number of
        /// bytes specified by <see cref="DescriptorConstants.HeaderLength"/>.</param>
        /// <remarks>Do not marshal this struct directly from raw data. Use the constructor instead.</remarks>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="rawData"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown if <paramref name="rawData"/> contains fewer bytes than 
        /// <see cref="DescriptorConstants.HeaderLength"/>.</exception>
        internal RawDescriptor(byte[] rawData)
        {
            // clone to guarantee immutability against accidental aliasing
            this.rawData = rawData != null ? (byte[])rawData.Clone()
                : throw new ArgumentNullException(nameof(rawData), "Raw data cannot be null.");
            if (rawData.Length < DescriptorConstants.HeaderLength)
                throw new ArgumentException(
                    $"Raw data must contain at least {DescriptorConstants.HeaderLength} " +
                    $"bytes for Length and Descriptor Type.", nameof(rawData));
        }

        /// <summary>
        /// Size of USB Descriptor in Bytes.
        /// </summary>
        [Description("Size of USB Descriptor in Bytes.")]
        public byte Length { get => rawData[DescriptorConstants.LengthFieldOffset]; } // Length is always present due to check in ctor.

        /// <summary>
        /// USB Descriptor Type. Will show the type name in the UI or a number if not recognized.
        /// </summary>
        [Description("USB Descriptor Type.")]
        public UsbDescriptorType DescriptorType { get => (UsbDescriptorType)rawData[DescriptorConstants.TypeFieldOffset]; }

        /// <summary>
        /// Raw data of the USB Descriptor.
        /// </summary>
        [Description("Raw data of the USB Descriptor.")]
        public IReadOnlyList<byte> RawData => Array.AsReadOnly(rawData);

        /// <summary>
        /// Returns a string that represents the current object.
        /// </summary>
        /// <returns>A string that represents the current object.</returns>
        public override string ToString() => this.ToJoinedString();

        /// <summary>
        /// Returns a string representation of the object with each field joined using the specified separators.
        /// </summary>
        /// <param name="nameValueSeparator">The string to use between each field name and its corresponding value.</param>
        /// <param name="fieldSeparator">The string to use to separate each field-value pair in the resulting string.</param>
        /// <returns>A string that contains the object's fields and values, joined by the specified separators.</returns>
        public string ToString(string nameValueSeparator, string fieldSeparator)
            => this.ToJoinedString(nameValueSeparator, fieldSeparator);

        IEnumerable<KeyValuePair<string, string>> INameValueProvider.GetNameValuePairs()
        {
            yield return new KeyValuePair<string, string>(nameof(Length), Length.ToString());
            yield return new KeyValuePair<string, string>(nameof(DescriptorType), DescriptorType.ToString());
            yield return new KeyValuePair<string, string>(nameof(RawData), BitConverter.ToString(rawData));
        }
    }
}
