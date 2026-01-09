
namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// Transfer‑type codes for the <c>bmAttributes</c> byte of a USB
    /// Endpoint Descriptor (bits D1‒D0).
    /// </summary>
    public enum UsbTransferType : byte
    {
        /// <summary>00b – Control transfer.</summary>
        Control = 0x00,

        /// <summary>01b – Isochronous transfer.</summary>
        Isochronous = 0x01,

        /// <summary>10b – Bulk transfer.</summary>
        Bulk = 0x02,

        /// <summary>11b – Interrupt transfer.</summary>
        Interrupt = 0x03
    }
}
