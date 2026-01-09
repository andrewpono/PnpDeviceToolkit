using System.Runtime.InteropServices;


namespace Anp.UsbDeviceDescriptors
{
    internal static class DescriptorConstants
    {
        // Descriptor length field is a byte, so maximum length is 255 bytes.
        // Storing int to avoid frequent casting and accidental narrowing.
        internal const int MaxLength = byte.MaxValue;

        // Descriptor header: length + type fields.
        internal const int HeaderLength = 2;

        // Offsets of fields in the descriptor header.
        internal const int LengthFieldOffset = 0;
        internal const int TypeFieldOffset = 1;

        // Configuration descriptor length is fixed at 9 bytes. Cache it here.
        // This is the minimum length of a configuration descriptor blob.
        internal static readonly int ConfigurationDescriptorLength = Marshal.SizeOf<ConfigurationDescriptor>();
    }
}
