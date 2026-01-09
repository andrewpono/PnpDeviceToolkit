using System;

namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// Bit definitions for the bmAttributes byte of a
    /// USB Configuration Descriptor (USB 2.0 §9.6.3).
    /// </summary>
    [Flags]
    public enum UsbConfiguration : byte
    {
        #region Single-bit Flags
        /************************************************************************
         * USB 2.0 §9.6.3: Configuration Descriptor
         *   bmAttributes (1 byte)
         *
         *     D7: Reserved (set to 1)
         *     D6: Self-powered
         *     D5: Remote Wakeup
         *     D4..0: Reserved (set to 0)
         *
         * Note that bits D4..0 are reserved and must be zero.
         * Only bits D7, D6 and D5 are defined.
         ************************************************************************/

        /// <summary>Sentinel: no optional features (D6/D5).
        /// NOT a valid on-wire bmAttributes value by itself.</summary>
        None = 0x00,

        /// <summary>D5 (0x20) – Device can signal Remote Wake‑up.</summary>
        RemoteWakeup = 0x20,

        /// <summary>D6 (0x40) – Device is self‑powered.</summary>
        SelfPowered = 0x40,

        /// <summary>
        /// D7 (0x80) – Must always be set to 1. 
        /// Historically interpreted as “bus‑powered”.
        /// Every legal bmAttributes value includes this bit.
        /// </summary>
        MustBeSetBit = 0x80, // D7: must be 1

        #endregion

        #region Composite masks 

        /// <summary>Bits related to power and wake capability: 0x60.</summary>
        PowerAndWakeMask = SelfPowered | RemoteWakeup,              // 0x60

        /// <summary>D7 (must‑be‑1), Self‑powered, and Remote Wake‑up.</summary>
        KnownBitsMask = MustBeSetBit | SelfPowered | RemoteWakeup,  // 0xE0

        #endregion
    }
}
