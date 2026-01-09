using System;

namespace Anp.UsbDeviceDescriptors.DeviceIo
{
    /// <summary>
    /// USB Device IO Interface for possible testing/mocking.
    /// </summary>
    internal interface IUsbDeviceIo : IDisposable
    {
        /// <summary>
        /// Performs a synchronous DeviceIoControl call.
        /// </summary>
        /// <param name="ioControlCode">IO control code.</param>
        /// <param name="inBuffer">Input buffer, optional, may be null.</param>
        /// <param name="outBuffer">Output buffer, optional, may be null.</param>
        /// <returns>Number of bytes actually read.</returns>
        int Control(uint ioControlCode, SafeUnmanagedBuffer inBuffer,
                    SafeUnmanagedBuffer outBuffer);
    }
}
