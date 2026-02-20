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
    /// 
    /// Inherit from SafeHandle since handle == -1 is not defined as invalid in the API.
    /// https://learn.microsoft.com/en-us/dotnet/api/system.runtime.interopservices.safehandle?view=net-9.0
    /// 
    /// IMPORTANT: This SafeHandle also keeps a managed object alive (typically the callback delegate)
    /// for as long as the native notification registration is active. This prevents the callback
    /// from being garbage collected while Windows may still invoke it.
    /// </remarks>
    internal sealed class SafeCmNotificationHandle : SafeHandle
    {
        // Keep-alive root for the managed callback delegate (and its target watcher instance).
        // This prevents the delegate from being GC'd while the native registration is active.
        private object keepAlive;

        // Parameterless .ctor required for marshaling 'out SafeHandle' from P/Invoke.
        // Passing true tells SafeHandle it owns the native handle and must release it.
        private SafeCmNotificationHandle() : base(IntPtr.Zero, ownsHandle: true) { }

        // CM notification handles are pointers that may not follow the zero/minus-one convention.
        // Only NULL (zero) is defined as invalid:
        // https://learn.microsoft.com/en-us/windows/win32/api/CfgMgr32/nf-CfgMgr32-cm_unregister_notification
        public override bool IsInvalid => handle == IntPtr.Zero;

        /// <summary>
        /// Roots a managed object for the lifetime of this native registration.
        /// Call this immediately after a successful CM_Register_Notification.
        /// </summary>
        internal void SetKeepAlive(object value)
        {
            // value is expected to be the callback delegate (instance-method delegate roots the watcher too).
            keepAlive = value;
        }

        // the CLR takes care of invalid/closed checks.
        protected override bool ReleaseHandle()
        {
            var cr = NativeMethods.CM_Unregister_Notification(handle);

            // Break the keep-alive chain after we have unregistered (important to avoid extending lifetimes).
            // Nulling a field reference is allocation-free and CER-safe.
            keepAlive = null;

            // ReleaseHandle MUST NOT fail: returning false triggers the releaseHandleFailed MDA,
            // and this method runs in a CER. Log, but always report success to SafeHandle.
            if (cr != NativeMethods.CONFIGRET.CR_SUCCESS)
                // Don't use the logger here since it may be disposed already. Write to Debug instead.
                Debug.WriteLine($"{nameof(NativeMethods.CM_Unregister_Notification)} failed: {cr}");
            return true;
        }
    }
}
