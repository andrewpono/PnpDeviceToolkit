

namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// Usage-type codes for the <c>bmAttributes</c> byte of a USB
    /// Isochronous Endpoint Descriptor (bits D5–D4).
    /// Meaningful only when <see cref="UsbTransferType.Isochronous"/>.
    /// </summary>
    public enum UsbIsochronousUsage : byte
    {
        /// <summary>00b - Data endpoint.</summary>
        Data = 0x00,

        /// <summary>01b - Feedback endpoint.</summary>
        Feedback = 0x01,

        /// <summary>10b - Explicit feedback data endpoint.</summary>
        ExplicitFeedbackData = 0x02,

        /// <summary>11b - Reserved.</summary>
        Reserved = 0x03
    }
}
