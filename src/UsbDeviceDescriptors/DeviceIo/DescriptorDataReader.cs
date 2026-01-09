using System;
using System.ComponentModel;
using System.Runtime.InteropServices;


namespace Anp.UsbDeviceDescriptors.DeviceIo
{
    /// <summary>
    /// Static helper that issues IOCTL_USB_GET_DESCRIPTOR_FROM_NODE_CONNECTION and
    /// returns only the descriptor payload (header stripped).
    /// </summary>
    internal static class DescriptorDataReader
    {
        /// <summary>
        /// Reads any USB descriptor (device, configuration, string, …) from a hub‑port
        /// given the connection index and descriptor selector triplet.
        /// </summary>
        /// <param name="deviceIo">Open device I/O wrapper (<see cref="IUsbDeviceIo"/>).</param>
        /// <param name="portIndex">1‑based port index on the hub.</param>
        /// <param name="descriptorType">Standard USB descriptor type (e.g., 1 = Device).</param>
        /// <param name="descriptorIndex">Descriptor index (string #, configuration #, etc.).</param>
        /// <param name="langId">Language ID for string descriptors; 0 for others.</param>
        /// <param name="maxLength">Maximum number of bytes to return.</param>
        /// <returns>Raw descriptor bytes with no Win32 header.</returns>
        /// <exception cref="Win32Exception">Underlying IOCTL fails.</exception>
        /// <exception cref="InvalidOperationException">Driver returned an empty payload.</exception>
        internal static byte[] GetDescriptorData(
            IUsbDeviceIo deviceIo,
            uint portIndex,
            UsbDescriptorType descriptorType,
            byte descriptorIndex,
            ushort langId = 0,
            int maxLength = DescriptorConstants.MaxLength)
        {
            if (deviceIo == null)
                throw new ArgumentNullException(nameof(deviceIo));

            if (portIndex == 0)
                throw new ArgumentOutOfRangeException(nameof(portIndex),
                    "USB hub port indexes are 1-based (>= 1).");

            if (maxLength <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxLength), "Cannot be <= 0");

            if (maxLength > ushort.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(maxLength), "Must be ≤ 65535.");

            // Build Usb Descriptor Request header
            var request = new NativeMethods.UsbDescriptorRequest
            {
                ConnectionIndex = portIndex,
                SetupPacket = new NativeMethods.UsbSetupPacket
                {
                    bmRequest = 0x80, // DIR=IN (1<<7), TYPE=Standard (0<<5), RECIPIENT=Device (0<<4), USB 2.0 spec.
                    bRequest = NativeMethods.USB_REQUEST_GET_DESCRIPTOR,
                    wValue = (ushort)(((byte)descriptorType << 8) | descriptorIndex),
                    wIndex = langId,
                    wLength = checked((ushort)maxLength)
                }
            };

            int headerSize = Marshal.SizeOf<NativeMethods.UsbDescriptorRequest>();

            // Allocate combined IN/OUT buffer and copy header into it
            using (var buffer = new SafeUnmanagedBuffer(headerSize + maxLength))
            {
                Marshal.StructureToPtr(request, buffer.DangerousGetHandle(), fDeleteOld: false);

                // Issue synchronous IOCTL and get read byte count
                int bytesRead = deviceIo.Control(
                    NativeMethods.IOCTL_USB_GET_DESCRIPTOR_FROM_NODE_CONNECTION,
                    inBuffer: buffer,                   // header (request)
                    outBuffer: buffer);                 // receive data into the same block

                if (bytesRead <= headerSize)
                    throw new InvalidOperationException($"The hub returned no usable descriptor data for " +
                        $"{descriptorType} descriptor with index {descriptorIndex}: " +
                        $"not enough bytes, expected > {headerSize}, returned {bytesRead}");

                // Copy payload into managed array and return
                return buffer.ToArray(headerSize, bytesRead - headerSize);
            }
        }
    }
}
