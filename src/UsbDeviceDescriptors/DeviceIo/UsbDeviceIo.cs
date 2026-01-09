using Microsoft.Win32.SafeHandles;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;


namespace Anp.UsbDeviceDescriptors.DeviceIo
{
    /// <summary>
    /// Thin, test-friendly wrapper around Win32 CreateFile, 
    /// DeviceIoControl and related APIs. Raw I/O only.
    /// </summary>
    //[SuppressUnmanagedCodeSecurity] // lowers P/Invoke cost; safe because we restrict inputs
    internal sealed class UsbDeviceIo : IUsbDeviceIo
    {
        internal bool IsDisposed { get; private set; }

        private readonly SafeFileHandle _handle;

        private UsbDeviceIo(SafeFileHandle handle) =>
            _handle = handle ?? throw new ArgumentNullException(nameof(handle));

        #region Factory

        /// <summary>
        /// Opens a device path (e.g. \\?\usb#vid_046d&amp;pid_c534#…) for I/O.
        /// </summary>
        /// <param name="hubPathOrInstanceId">Accepts instance ID (internally derives the hub interface path),
        /// or a full hub device interface path starting with \\?\ or \??\.</param>
        /// <returns>Open device I/O wrapper (<see cref="IUsbDeviceIo"/>).</returns>
        /// <exception cref="Win32Exception">Win32 error when the device cannot be opened.</exception>
        internal static IUsbDeviceIo Open(string hubPathOrInstanceId)
        {
            if (string.IsNullOrWhiteSpace(hubPathOrInstanceId))
                throw new ArgumentException("Device ID cannot be empty.", nameof(hubPathOrInstanceId));

            // test for device path.
            if (!IsDeviceInterfacePath(hubPathOrInstanceId))
                hubPathOrInstanceId = BuildHubPathFromInstanceId(hubPathOrInstanceId);

            // This library uses non-overlapped (synchronous) I/O only.
            return Open(hubPathOrInstanceId, FileAccess.ReadWrite, FileShare.ReadWrite, false);
        }


        /// <summary>
        /// Opens a device path (e.g. \\?\usb#vid_046d&amp;pid_c534#…) for I/O.
        /// Generic method with access, share and overlapped options.
        /// </summary>
        /// <param name="devicePath">Device path to open.</param>
        /// <param name="access">Requested access mode (default: read/write).</param>
        /// <param name="share">Requested sharing mode (default: read/write).</param>
        /// <param name="overlapped">Whether to open the device for overlapped (async) I/O (default: false).</param>
        /// <returns>Open device I/O wrapper (<see cref="IUsbDeviceIo"/>).</returns>
        /// <exception cref="Win32Exception">Win32 error when the device cannot be opened.</exception>
        private static IUsbDeviceIo Open(
            string devicePath,
            FileAccess access = FileAccess.ReadWrite,
            FileShare share = FileShare.ReadWrite,
            bool overlapped = false)
        {
            if (string.IsNullOrWhiteSpace(devicePath))
                throw new ArgumentException("Device path cannot be empty.", nameof(devicePath));

            var handle = NativeMethods.CreateFile(
                devicePath,
                access == FileAccess.Read
                    ? NativeMethods.GENERIC_READ
                    : access == FileAccess.Write
                        ? NativeMethods.GENERIC_WRITE
                        : NativeMethods.GENERIC_READ | NativeMethods.GENERIC_WRITE,
                (uint)share,
                IntPtr.Zero, // lpSecurityAttributes
                NativeMethods.OPEN_EXISTING,
                NativeMethods.FILE_ATTRIBUTE_NORMAL
                | (overlapped ? NativeMethods.FILE_FLAG_OVERLAPPED : 0));

            if (handle.IsInvalid)
                throw new Win32Exception(Marshal.GetLastWin32Error(),
                    $"Unable to open device '{devicePath}'.");

            return new UsbDeviceIo(handle);
        }

        #endregion

        #region Sync IOCTL

        /// <inheritdoc/>
        public int Control(uint ioControlCode, SafeUnmanagedBuffer inBuffer, SafeUnmanagedBuffer outBuffer)
        {
            if (IsDisposed || _handle.IsInvalid)
                throw new ObjectDisposedException(nameof(UsbDeviceIo), "Cannot access a disposed object.");

            bool res = NativeMethods.DeviceIoControl(
                _handle,
                ioControlCode,
                inBuffer,
                (uint)(inBuffer?.Capacity ?? 0),
                outBuffer,
                (uint)(outBuffer?.Capacity ?? 0),
                out int bytesReturned); // synchronous call

            if (!res)
                ThrowLastWin32Exception($"{nameof(NativeMethods.DeviceIoControl)} (IO Control Code: {ioControlCode:X8})");

            return bytesReturned;
        }

        #endregion

        #region Helpers & disposal

        private static bool IsDeviceInterfacePath(string p)
        {
            if (string.IsNullOrEmpty(p))
                return false;
            if (!(p.StartsWith(@"\\?\") || p.StartsWith(@"\??\")))
                return false;
            int open = p.IndexOf('{');
            int close = p.IndexOf('}', open + 1);
            return open >= 0 && close > open; // GUID present
        }

        private static string BuildHubPathFromInstanceId(string instanceID)
        {
            StringBuilder stringBuilder = new StringBuilder(@"\\?\");
            stringBuilder.Append(instanceID.Replace(@"\", "#"));
            // USB hub GUID. The only possible parent node for USB devices.
            stringBuilder.Append("#{f18a0e88-c30c-11d0-8815-00a0c906bed8}");
            return stringBuilder.ToString();
        }

        internal static void ThrowLastWin32Exception(string api)
        {
            int errorCode = Marshal.GetLastWin32Error();
            string systemText = new Win32Exception(errorCode).Message;

            // combine message + Win32 text
            throw new Win32Exception(errorCode, $"{api} failed: {systemText}");
        }

        public void Dispose()
        {
            if (!IsDisposed)
            {
                _handle.Dispose();
                IsDisposed = true;
            }
        }

        #endregion
    }
}
