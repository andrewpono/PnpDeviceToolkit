

namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// Synchronization type codes for the <c>bmAttributes</c> byte of a USB
    /// Isochronous Endpoint Descriptor (bits D3–D2).
    /// Meaningful only when <see cref="UsbTransferType.Isochronous"/>.
    /// </summary>
    public enum UsbIsochronousSync : byte
    {
        /// <summary>00b - No synchronization.</summary>
        NoSynchronization = 0x00,

        /// <summary>01b - Asynchronous.</summary>
        Asynchronous = 0x01,

        /// <summary>10b - Adaptive.</summary>
        Adaptive = 0x02,

        /// <summary>11b - Synchronous.</summary>
        Synchronous = 0x03
    }
}
