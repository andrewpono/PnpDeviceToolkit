using System;

namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// Specifies options for reading USB device descriptors.
    /// </summary>
    /// <remarks>This enumeration allows a bitwise combination of its member values. Use these options to
    /// control which parts of the USB device descriptors are read, potentially affecting performance and USB
    /// traffic.</remarks>
    [Flags]
    public enum ReadOptions
    {
        /// <summary>
        /// No configurations or strings are read.
        /// </summary>
        None = 0,

        /// <summary>
        /// Include configuration and sub-descriptors, 
        /// otherwise only the device descriptor is read.
        /// </summary>
        Configurations = 1 << 0,

        /// <summary>
        /// Include strings. Causes additional USB traffic.
        /// String descriptors may not be available if the device is in low power state.
        /// </summary>
        Strings = 1 << 1,

        /// <summary>
        /// Configurations and strings are read. 
        /// String descriptors may not be available if the device is in low power state.
        /// </summary>
        All = Configurations | Strings
    }
}