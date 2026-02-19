using Anp.PnpDeviceDiscovery.Diagnostics;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;


namespace Anp.PnpDeviceDiscovery.Interop
{
    /// <summary>
    /// Represents a safe handle for a Configuration Manager (CM) notification registration.
    /// </summary>
    /// <remarks>This handle ensures proper release of the associated CM notification registration  when it is
    /// no longer needed. Automatically calls CM_Unregister_Notification when disposed.
    /// Inherit from SafeHandle since handle == -1 is not defined as invalid in the API.
    /// https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.safehandle?view=net-9.0</remarks>
    internal sealed class SafeCmNotificationHandle : SafeHandle
    {
        // Parameterless .ctor required for marshaling 'out SafeHandle' from P/Invoke.
        // Passing true tells the SafeHandle infrastructure that this object owns the native handle
        // and must call the overridden ReleaseHandle() when the wrapper is disposed or finalized.
        private SafeCmNotificationHandle() : base(IntPtr.Zero, ownsHandle: true) { }

        // CM notification handles are pointers that may not follow the zero/minus-one convention.
        // Only NULL (zero) is defined as invalid:
        // https://learn.microsoft.com/en-us/windows/win32/api/CfgMgr32/nf-CfgMgr32-cm_unregister_notification
        public override bool IsInvalid => handle == IntPtr.Zero;

        // the CLR takes care of invalid/closed checks.
        protected override bool ReleaseHandle()
        {
            var cr = NativeMethods.CM_Unregister_Notification(handle);
            // ReleaseHandle MUST NOT fail: returning false triggers the releaseHandleFailed MDA,
            // and this method runs in a CER. Log, but always report success to SafeHandle.
            if (cr != NativeMethods.CONFIGRET.CR_SUCCESS)
                // Don't use the logger here since it may be disposed already. Write to Debug instead.
                Debug.WriteLine($"{nameof(NativeMethods.CM_Unregister_Notification)} failed: {cr}");
            return true;
        }
    }
}
