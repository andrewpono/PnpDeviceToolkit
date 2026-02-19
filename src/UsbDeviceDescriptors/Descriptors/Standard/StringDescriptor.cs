using Anp.UsbDeviceDescriptors.Descriptors;
using Anp.UsbDeviceDescriptors.Formatting;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;


namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// USB String Descriptor (USB 2.0 §9.6.7).
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Unicode)]
    public readonly struct StringDescriptor : INameValueProvider
    {
        /// <summary>
        /// Size of USB Descriptor in Bytes.
        /// </summary>
        [Description("Size of USB Descriptor in Bytes")]
        public readonly byte Length;

        /// <summary>
        /// USB Descriptor Type. Will show the type in the UI or a number if not recognized.
        /// </summary>
        [Description("USB Descriptor Type.")]
        public readonly UsbDescriptorType DescriptorType;

        /// <summary>
        /// String data in UTF-16 format.
        /// </summary>
        [Description("String data in UTF-16 format.")]
        // maximum length of a string descriptor: max descr length without Length and DescriptorType fields / 2 (UTF-16).
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = (DescriptorConstants.MaxLength - DescriptorConstants.HeaderLength) / sizeof(char))]
        public readonly string String;

        //////////////////////////////////////////////////////////////////
        // These are not part of the USB descriptor. Struct metadata only.
        //////////////////////////////////////////////////////////////////

        /// <summary>
        /// Returns true if the device-reported <see cref="Length"/> does not match
        /// the actual byte length of <see cref="String"/> as encoded in UTF-16 plus the 2-byte header.
        /// A mismatch indicates the device firmware reported an incorrect <c>bLength</c> value.
        /// </summary>
        public bool HasLengthMismatch
        {
            get
            {
                // bLength must equal: 2 (header) + number of UTF-16 bytes in the string.
                // String is null when the buffer contained no string data.
                int expectedLength = DescriptorConstants.HeaderLength + (String?.Length ?? 0) * sizeof(char);
                return Length != expectedLength;
            }
        }

        /// <summary>
        /// A human-readable note describing the anomaly when <see cref="HasLengthMismatch"/> is true;
        /// null when the descriptor is well-formed.
        /// </summary>
        public string DiagnosticNote
        {
            get
            {
                if (!HasLengthMismatch)
                    return null;
                int expectedLength = DescriptorConstants.HeaderLength + (String?.Length ?? 0) * sizeof(char);
                return $"bLength={Length} does not match actual encoded length={expectedLength}";
            }
        }

        /// <summary>
        /// Returns a string that represents the current object.
        /// </summary>
        /// <returns>A string that represents the current object.</returns>
        public override string ToString() => this.ToJoinedString();

        /// <summary>
        /// Returns a string representation of the object with each field joined by the specified separators.
        /// </summary>
        /// <remarks>Use this method to customize the formatting of the object's string representation,
        /// such as when displaying or logging its contents.</remarks>
        /// <param name="nameValueSeparator">The string to use between each field name and its corresponding value.</param>
        /// <param name="fieldSeparator">The string to use to separate each field-value pair.</param>
        /// <returns>A string that contains the object's fields and values, joined using the specified separators.</returns>
        public string ToString(string nameValueSeparator, string fieldSeparator)
            => this.ToJoinedString(nameValueSeparator, fieldSeparator);

        IEnumerable<KeyValuePair<string, string>> INameValueProvider.GetNameValuePairs()
        {
            yield return new KeyValuePair<string, string>(nameof(Length), Length.ToString());
            yield return new KeyValuePair<string, string>(nameof(DescriptorType), DescriptorType.ToString());
            yield return new KeyValuePair<string, string>(nameof(String), String);
            if (HasLengthMismatch)
                yield return new KeyValuePair<string, string>(nameof(DiagnosticNote), DiagnosticNote);
        }
    }
}
