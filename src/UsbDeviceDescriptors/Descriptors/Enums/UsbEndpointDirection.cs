

namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// USB Endpoint Direction (bit 7 of Endpoint Address).
    /// Ignored for Control Endpoints.
    /// </summary>
    public enum UsbEndpointDirection : byte
    {
        /// <summary>
        /// Represents the direction of data flow as output.
        /// </summary>
        Out = 0x00,

        /// <summary>
        /// Represents the input direction for a data flow or operation.
        /// </summary>
        In = 0x01
    }
}
