using Microsoft.Win32.SafeHandles;
using System;
using System.Runtime.InteropServices;


namespace Anp.UsbDeviceDescriptors.DeviceIo
{
    internal static class NativeMethods
    {
        #region constants

        // Desired Access
        internal const uint GENERIC_READ = 0x80000000;
        internal const uint GENERIC_WRITE = 0x40000000;

        // Creation Disposition
        internal const uint OPEN_EXISTING = 3;

        // Flags & attributes
        internal const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;
        internal const uint FILE_FLAG_OVERLAPPED = 0x40000000;

        // IOCTL codes for USB device control, defined in usbioctl.h
        internal const int IOCTL_USB_GET_DESCRIPTOR_FROM_NODE_CONNECTION = 0x220410;

        // Defined in section 9.3.2 of the Universal Serial Bus (USB) specification
        internal const byte USB_REQUEST_GET_DESCRIPTOR = 0x06;

        #endregion

        #region structures

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        internal struct UsbSetupPacket
        {
            internal byte bmRequest;
            internal byte bRequest;
            internal ushort wValue;
            internal ushort wIndex;
            internal ushort wLength;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        internal struct UsbDescriptorRequest
        {
            internal uint ConnectionIndex;
            internal UsbSetupPacket SetupPacket;
            // Followed by an unbounded data buffer
        }

        #endregion

        #region Methods

        // Sends a control code directly to a specified device driver,
        // causing the corresponding device to perform the corresponding operation.
        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool DeviceIoControl(
            SafeFileHandle hDevice,
            uint dwIoControlCode,
            SafeUnmanagedBuffer inBuffer,
            uint nInBufferSize,
            SafeUnmanagedBuffer outBuffer,
            uint nOutBufferSize,
            out int bytesReturned,
            IntPtr lpOverlapped = default);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        internal static extern SafeFileHandle CreateFile(
            string lpFileName,
            uint dwDesiredAccess,
            uint dwShareMode,
            IntPtr lpSecurityAttributes,
            uint dwCreationDisposition,
            uint dwFlagsAndAttributes = 0,
            IntPtr hTemplateFile = default);

        #endregion
    }
}
