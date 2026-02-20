using Anp.PnpDeviceDiscovery.Diagnostics;
using Anp.PnpDeviceDiscovery.Interop;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using static Anp.PnpDeviceDiscovery.Interop.NativeMethods;


namespace Anp.PnpDeviceDiscovery
{
    /// <summary>
    /// Monitors Plug and Play (PnP) device interface arrival and removal events using the Configuration Manager
    /// (CfgMgr32) API. Raises notifications when devices matching the specified filter are connected or disconnected.
    /// </summary>
    /// <remarks>Use <see cref="StartWatching(Guid)"/> to begin monitoring for device interface events and
    /// <see cref="StopWatching(Guid)"/> to stop. Subscribe to the <see cref="DeviceArrived"/> and <see
    /// cref="DeviceRemoved"/> events to receive notifications when devices are added or removed. Set <see
    /// cref="DevicePathFilter"/> to limit notifications to devices whose paths contain a specific substring
    /// (case-insensitive). This class is thread-safe and should be disposed when no longer needed to release system
    /// resources.
    /// <para>
    /// <b>Lifetime:</b> The watcher instance is kept alive automatically for as long as a native notification
    /// registration is active (i.e. between <see cref="StartWatching(Guid)"/> and the corresponding
    /// <see cref="StopWatching(Guid)"/> or <see cref="Dispose()"/>). Callers do not need to hold an explicit
    /// reference solely to prevent garbage collection, but should still dispose the instance when done to
    /// release system resources promptly.
    /// </para></remarks>
    public sealed class PnpDeviceWatcher : IDisposable
    {
        // Keep track of all handles for registered notifications.
        private readonly Dictionary<Guid, SafeCmNotificationHandle> registeredGuids 
            = new Dictionary<Guid, SafeCmNotificationHandle>();

        // The callback delegate is stored as a field so the same instance is passed to every
        // CM_Register_Notification call. Each SafeCmNotificationHandle roots it via SetKeepAlive,
        // keeping this watcher alive for the duration of each active native registration.
        private readonly CmNotifyCallback deviceNotificationCallback;

        // Lock object for ensuring thread safety.
        private readonly object lockObject = new object();

        // Making the filter volatile eliminates the need for locking on reads.
        private volatile string devicePathFilter = string.Empty;

        // Volatile disposed flag for quick checks.
        private volatile bool disposedValue;

        /// <summary>
        /// Occurs when a device interface matching the filter has arrived.
        /// Fires on a thread pool thread, UI marshal if needed.
        /// </summary>
        public event EventHandler<PnpDeviceInfo> DeviceArrived;

        /// <summary>
        /// Occurs when a device interface matching the filter has been removed.
        /// Fires on a thread pool thread, UI marshal if needed.
        /// </summary>
        public event EventHandler<PnpDeviceInfo> DeviceRemoved;

        /// <summary>
        /// Notification filter. The event is triggered only if the device path contains this string.
        /// Substring match (case‑insensitive).
        /// Set this to avoid firing extra events when watching for a specific device.
        /// </summary>
        public string DevicePathFilter
        {
            get { return devicePathFilter; }
            set { devicePathFilter = value; }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PnpDeviceWatcher"/> class.
        /// </summary>
        public PnpDeviceWatcher()
        {
            // Initialize and store the delegate.
            deviceNotificationCallback = DeviceNotificationCallback;
        }

        /// <summary>
        /// Begins monitoring for device interface arrival and removal notifications 
        /// for the specified device interface class or for all device interface classes.
        /// </summary>
        /// <remarks>Specifying <see cref="Guid.Empty"/> may result in a large number of notifications.
        /// Use this option only when the specific device interface class is unknown 
        /// and you need to determine the appropriate GUID.</remarks>
        /// <param name="interfaceClassGuid">The GUID of the device interface class to monitor. 
        /// Specify <see cref="Guid.Empty"/> or omit to monitor all device interface classes.</param>
        /// <exception cref="Win32Exception">Thrown if the underlying API call fails.</exception>
        /// <exception cref="ObjectDisposedException">Thrown if this instance has been disposed.</exception>
        public void StartWatching(Guid interfaceClassGuid = default)
        {
            ThrowIfDisposed();

            List<SafeCmNotificationHandle> staleHandles = null;

            lock (lockObject)
            {
                ThrowIfDisposed();

                if (registeredGuids.ContainsKey(interfaceClassGuid))
                {
                    PnpDiag.Debug($"Already watching for GUID {interfaceClassGuid}");
                    return;
                }

                if (registeredGuids.ContainsKey(Guid.Empty))
                {
                    PnpDiag.Debug("Already watching for all GUIDs");
                    return;
                }

                // Register first; if this fails, existing registrations remain unchanged.
                var filter = CM_NOTIFY_FILTER.CreateForDeviceInterface(interfaceClassGuid);

                var cr = CM_Register_Notification(
                    ref filter,
                    IntPtr.Zero,
                    deviceNotificationCallback,
                    out SafeCmNotificationHandle newHandle);

                ThrowOnCfgError(cr, nameof(CM_Register_Notification));

                // Keep the callback delegate (and this watcher instance) alive until unregistration.
                newHandle.SetKeepAlive(deviceNotificationCallback);

                // If switching to "all", snapshot+clear prior specific registrations only after successful registration.
                if (interfaceClassGuid == Guid.Empty && registeredGuids.Count > 0)
                    staleHandles = SnapshotAndClearHandles();

                registeredGuids[interfaceClassGuid] = newHandle;
            }

            // Unregister stale handles outside the lock.
            if (staleHandles != null)
            {
                foreach (var h in staleHandles)
                {
                    try { h?.Dispose(); }
                    catch (Exception ex) { PnpDiag.ReportError($"Failed to unregister notification: {ex}", ex); }
                }
            }
        }

        /// <summary>
        /// Stops watching for device interface notifications for a specific device interface class
        /// or for all registered classes.
        /// </summary>
        /// <param name="interfaceClassGuid">The GUID of the device interface class to stop watching.
        /// Specify <see cref="Guid.Empty"/> or omit to stop watching for all previously registered classes.</param>
        /// <exception cref="ObjectDisposedException">Thrown if this instance has been disposed.</exception>
        public void StopWatching(Guid interfaceClassGuid = default)
        {
            ThrowIfDisposed();

            List<SafeCmNotificationHandle> handlesToDispose;

            lock (lockObject)
            {
                // Check disposed again inside the lock
                ThrowIfDisposed();

                if (interfaceClassGuid == Guid.Empty)
                {
                    handlesToDispose = SnapshotAndClearHandles();
                }
                else if (registeredGuids.TryGetValue(interfaceClassGuid, out var handle))
                {
                    handlesToDispose = new List<SafeCmNotificationHandle> { handle };
                    registeredGuids.Remove(interfaceClassGuid);
                }
                else
                {
                    return;
                }
            }

            // Unregister outside the lock — CM_Unregister_Notification may block
            // waiting for in-flight callbacks, and callbacks must not re-enter this lock.
            foreach (var h in handlesToDispose)
            {
                // Dispose should not throw; just in case, report and continue.
                try { h?.Dispose(); }
                catch (Exception ex) { PnpDiag.ReportError($"Failed to unregister notification: {ex}", ex); }
            }
        }

        // Snapshots all registered handles into a new list and clears the dictionary.
        // MUST be called while holding lockObject.
        private List<SafeCmNotificationHandle> SnapshotAndClearHandles()
        {
            var snapshot = new List<SafeCmNotificationHandle>(registeredGuids.Values);
            registeredGuids.Clear();
            return snapshot;
        }

        // The callback method that processes device notifications from the system. Must be quick.
        // Note: since the symbolic link is a variable-length string at the end of the structure,
        // use pointer to the event data struct and manually marshal it.
        // Alternative is to use a fixed-size MAX_PATH char buffer, but that risks truncation.
        private WinError DeviceNotificationCallback(
            IntPtr hNotify,
            IntPtr context,
            CM_NOTIFY_ACTION action,
            IntPtr pEventData,
            uint eventDataSize)
        {
            //PnpDiag.Debug($"{this}: Notification received. Action: {action}, DevicePath: {devicePath}");

            // Guard against exceptions in the callback (overflow from the length math, or unexpected marshaling issue).
            // Exceptions on a native callback thread can tear down the process
            try
            {
                // If already disposed, ignore late/in-flight callbacks quickly.
                if (disposedValue)
                    return WinError.ERROR_SUCCESS;

                // Validate pointer and size before any reads
                if (pEventData == IntPtr.Zero || eventDataSize > int.MaxValue)
                {
                    PnpDiag.ReportError($"Invalid event data pointer or size: {pEventData}, {eventDataSize}");
                    return WinError.ERROR_SUCCESS;  
                }

                // Already validated to be within int range
                int eventSize = (int)eventDataSize;
                
                if (eventSize < CmNotifyEventDataLayout.MinBytes)
                {
                    PnpDiag.ReportError($"Invalid event data size: {eventSize} (min {CmNotifyEventDataLayout.MinBytes})");
                    return WinError.ERROR_SUCCESS;
                }

                // Read FilterType without marshaling the whole structure
                var filterType = (CM_NOTIFY_FILTER_TYPE)Marshal.ReadInt32(pEventData, CmNotifyEventDataLayout.FilterTypeOffset);
                
                if (filterType != CM_NOTIFY_FILTER_TYPE.CM_NOTIFY_FILTER_TYPE_DEVICEINTERFACE)
                {
                    PnpDiag.ReportError($"Ignoring unexpected filter type {filterType}");
                    return WinError.ERROR_SUCCESS;
                }

                // Compute the string length within bounds, exclude terminal '\0'
                int symLinkByteCount = eventSize - CmNotifyEventDataLayout.SymbolicLinkOffset - sizeof(char);

                // Sanity check on the symbolic link size
                if (symLinkByteCount <= 0 ||
                    symLinkByteCount > (int)CfgMgr32Limits.MaxSymbolicLinkBytes ||
                    (symLinkByteCount % sizeof(char)) != 0)
                {
                    PnpDiag.ReportError($"Invalid symbolic link size: {symLinkByteCount} bytes");
                    return WinError.ERROR_SUCCESS;
                }

                int symLinkCharCount = symLinkByteCount / sizeof(char);
                IntPtr symLinkPtr = IntPtr.Add(pEventData, CmNotifyEventDataLayout.SymbolicLinkOffset);

                // Bounded copy from callback-owned buffer
                string devicePath = Marshal.PtrToStringUni(symLinkPtr, symLinkCharCount);
                
                if (string.IsNullOrEmpty(devicePath))
                {
                    PnpDiag.ReportError("Empty device path in notification");
                    return WinError.ERROR_SUCCESS;
                }

                // Apply the user-defined string filter if it exists.
                var currentFilter = devicePathFilter;
                if (!string.IsNullOrWhiteSpace(currentFilter)
                    && devicePath.IndexOf(currentFilter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    return WinError.ERROR_SUCCESS;
                }

                // process asynchronously to avoid blocking the callback.
                // A task per event is acceptable since events should be infrequent.
                // Avoid monitoring too many devices at once (use DI Class and DevicePathFilter to limit).
                Task.Run(() => OnDeviceAction(action, devicePath));

                return WinError.ERROR_SUCCESS;
            }
            catch (Exception ex)
            {
                PnpDiag.ReportError($"Callback exception: {ex}", ex);
                return WinError.ERROR_SUCCESS;
            }
        }

        // Since this runs on a thread pool thread as fire-and-forget task,
        // care must be taken with exceptions.
        // If a subscriber throws, it should not affect other subscribers or crash the process.
        // A watcher should not let exceptions bubble out of its internal callback path.
        private void OnDeviceAction(CM_NOTIFY_ACTION action, string devicePath)
        {
            // Avoid late events after a watcher is disposed.
            if (disposedValue)
                return;

            PnpDeviceInfo devInfo;

            // Guard the factory step, even though it should not throw.
            try
            {
                devInfo = PnpDeviceInfoFactory.Create(devicePath);
            }
            catch (Exception ex)
            {
                PnpDiag.ReportError($"Create failed for {devicePath}: {ex}", ex);
                //RaiseError(action, devicePath, null, ex); // optional “error” event to consumers
                return; // don’t proceed to subscribers
            }

            // Raise the correct event, isolating each subscriber
            // so one bad subscriber does not affect others.
            switch (action)
            {
                case CM_NOTIFY_ACTION.CM_NOTIFY_ACTION_DEVICEINTERFACEARRIVAL:
                    SafeRaise(DeviceArrived, devInfo, action, devicePath);
                    break;

                case CM_NOTIFY_ACTION.CM_NOTIFY_ACTION_DEVICEINTERFACEREMOVAL:
                    SafeRaise(DeviceRemoved, devInfo, action, devicePath);
                    break;

                default:
                    PnpDiag.ReportError($"Unknown action {action} for {devicePath}");
                    break;
            }
        }

        // Raise an event, isolating each subscriber so one bad subscriber does not affect others.
        private void SafeRaise(EventHandler<PnpDeviceInfo> evt,
                               PnpDeviceInfo devInfo,
                               CM_NOTIFY_ACTION action,
                               string devicePath)
        {
            var snapshot = evt;
            if (snapshot == null)
                return;

            foreach (var d in snapshot.GetInvocationList())
            {
                try
                {
                    ((EventHandler<PnpDeviceInfo>)d)(this, devInfo);
                }
                catch (Exception ex)
                {
                    PnpDiag.ReportError($"Subscriber threw during {action} for {devicePath}: {ex}", ex);
                    // do NOT rethrow; continue to other subscribers.
                }
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposedValue)
                throw new ObjectDisposedException(nameof(PnpDeviceWatcher));
        }

        private void Dispose(bool disposing)
        {
            // Fast path: already disposed
            if (disposedValue)
                return;

            List<SafeCmNotificationHandle> handlesToDispose = null;

            // Make disposal atomic with respect to StartWatching/StopWatching:
            // mark disposed and snapshot/clear registrations under the same lock.
            lock (lockObject)
            {
                if (disposedValue)
                    return;

                disposedValue = true;

                if (disposing && registeredGuids.Count > 0)
                {
                    // snapshot and clear registeredGuids under the lock
                    handlesToDispose = new List<SafeCmNotificationHandle>(registeredGuids.Values);
                    registeredGuids.Clear();
                }
                else
                {
                    // Clear registrations even if not disposing (best effort); handles will be released by SafeHandle finalization.
                    registeredGuids.Clear();
                }
            }

            // Unregister outside the lock to avoid holding the lock during native calls.
            if (handlesToDispose != null)
            {
                foreach (var h in handlesToDispose)
                {
                    try
                    {
                        // dispose the saved handles outside the lock
                        h?.Dispose();
                    }
                    catch (Exception ex)
                    {
                        // Dispose should not throw; report and continue.
                        PnpDiag.ReportError($"Failed to unregister notification: {ex}", ex);
                    }
                }
            }
        }

        /// <summary>
        /// Releases the resources used by the current instance of the class.
        /// </summary>
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
