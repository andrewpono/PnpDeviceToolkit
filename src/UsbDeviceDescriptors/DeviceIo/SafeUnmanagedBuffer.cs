using Microsoft.Win32.SafeHandles;
using System;
using System.Runtime.InteropServices;


namespace Anp.UsbDeviceDescriptors.DeviceIo
{
    /// <summary>
    /// Wraps a block of unmanaged memory allocated with <see cref="Marshal.AllocHGlobal(IntPtr)"/>,
    /// intended for use as the IN/OUT buffer passed to Win32 interop.
    /// Because it derives from <see cref="SafeHandleZeroOrMinusOneIsInvalid"/>,
    /// the runtime will reliably free the memory when the instance is disposed
    /// *or* when a finalizer runs (e.g., in the case of exceptions).
    /// </summary>
    internal sealed class SafeUnmanagedBuffer : SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>The size of the unmanaged buffer, in bytes.</summary>
        internal int Capacity { get; }

        // Parameterless ctor required by SafeHandle for P/Invoke marshalling.
        public SafeUnmanagedBuffer() : base(ownsHandle: true) { }

        /// <summary>Allocates an unmanaged buffer of the given size.</summary>
        /// <exception cref="OutOfMemoryException">Allocation failed.</exception>
        internal SafeUnmanagedBuffer(int sizeInBytes) : base(ownsHandle: true)
        {
            if (sizeInBytes <= 0)
                throw new ArgumentOutOfRangeException(nameof(sizeInBytes), "Size must be positive.");

            SetHandle(Marshal.AllocHGlobal(sizeInBytes));

            if (IsInvalid)
                throw new OutOfMemoryException($"Unable to allocate {sizeInBytes} bytes of unmanaged memory.");

            Capacity = sizeInBytes;
        }

        /// <inheritdoc/>
        protected override bool ReleaseHandle()
        {
            if (!IsInvalid)
            {
                Marshal.FreeHGlobal(handle);
            }
            // Always return true; nothing to retry on failure.
            return true;
        }

        /// <summary>
        /// Obtains a managed copy of the <paramref name="count"/> bytes 
        /// starting from <paramref name="startIndex"/>.
        /// </summary>
        internal byte[] ToArray(int startIndex, int count)
        {
            if (startIndex < 0 || startIndex >= Capacity)
                throw new ArgumentOutOfRangeException(nameof(startIndex));
            if (count < 0 || (long)startIndex + count > Capacity)
                throw new ArgumentOutOfRangeException(nameof(count));
            var managed = new byte[count];
            Marshal.Copy(IntPtr.Add(handle, startIndex), managed, 0, count);
            return managed;
        }

        /// <summary>Writes <paramref name="data"/> into the unmanaged buffer.</summary>
        internal void Write(byte[] data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            if (data.Length > Capacity)
                throw new ArgumentException("Data longer than buffer.", nameof(data));

            Marshal.Copy(data, 0, handle, data.Length);
        }
    }
}
