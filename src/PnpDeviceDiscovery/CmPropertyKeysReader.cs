using Anp.PnpDeviceDiscovery.Diagnostics;
using Anp.PnpDeviceDiscovery.Interop;
using System;
using System.Collections.Generic;
using static Anp.PnpDeviceDiscovery.Interop.NativeMethods;


namespace Anp.PnpDeviceDiscovery
{
    internal static class CmPropertyKeysReader
    {
        /// <summary>
        /// Enumerate all device interface property keys.
        /// </summary>
        /// <param name="interfacePath">PnP device interface path, e.g. "\\?\USB#VID_...".</param>
        /// <returns>A collection of property keys if found, or an empty collection.</returns>
        internal static IReadOnlyList<DEVPROPKEY> EnumerateInterfacePropertyKeys(string interfacePath) =>
            EnumerateKeysCore(interfacePath,
                              CM_Get_Device_Interface_Property_Keys,
                              nameof(CM_Get_Device_Interface_Property_Keys));

        /// <summary>
        /// Enumerate all DevNode property keys.
        /// </summary>
        /// <param name="devInst">DEVINST obtained from CM_Locate_DevNode.</param>
        /// <returns>A collection of property keys if found, or an empty collection.</returns>
        internal static IReadOnlyList<DEVPROPKEY> EnumerateDevNodePropertyKeys(uint devInst) =>
            EnumerateKeysCore(devInst,
                              CM_Get_DevNode_Property_Keys,
                              nameof(CM_Get_DevNode_Property_Keys));

        /// <summary>
        /// Delegate that wraps the CM_* API call.
        /// </summary>
        /// <typeparam name="TId">Type of the API call device identifier.</typeparam>
        /// <param name="id">API call device identifier.</param>
        /// <param name="buffer">Target buffer, or null for size query.</param>
        /// <param name="count">On input: capacity of <paramref name="buffer"/>.
        /// On output: number of elements written, or required size.</param>
        /// <returns>CR_ error code.</returns>
        private delegate CONFIGRET GetPropertyKeysProc<TId>(TId id, DEVPROPKEY[] buffer, ref uint count);

        /// <summary>
        /// Core implementation for enumerating property keys with a two-phase query.
        /// </summary>
        /// <typeparam name="TId">Type of the API call device identifier.</typeparam>
        /// <param name="id">API call device identifier.</param>
        /// <param name="nativeGetPropertyKeys">Delegate that calls the underlying CM_* API.</param>
        /// <param name="apiLabel">Optional label used in diagnostics.
        /// if null, falls back to nativeGetPropertyKeys.Method.Name.</param>
        /// <returns>An array of property keys if found, or an empty array.</returns>
        private static DEVPROPKEY[] EnumerateKeysCore<TId>(TId id,
            GetPropertyKeysProc<TId> nativeGetPropertyKeys, string apiLabel = null)
        {
            apiLabel = apiLabel ?? nativeGetPropertyKeys.Method?.Name ?? "Unknown API";
            uint requiredCount = 0;

            // Pass NULL + count=0 to query required element count (in DEVPROPKEY units).
            CONFIGRET cr = nativeGetPropertyKeys(id, null, ref requiredCount);

            // Accept both CR_BUFFER_SMALL (normal for "size query") and CR_SUCCESS (rare/empty).
            if (cr != CONFIGRET.CR_BUFFER_SMALL && cr != CONFIGRET.CR_SUCCESS)
            {
                PnpDiag.ReportError($"{apiLabel} count query error: {cr}, count: {requiredCount}");
                return Array.Empty<DEVPROPKEY>();
            }

            if (requiredCount == 0)
            {
                PnpDiag.Debug($"{apiLabel}: no properties found");
                return Array.Empty<DEVPROPKEY>();
            }

            // Sanity cap (count).
            if (requiredCount > CfgMgr32Limits.MaxDevicePropertyKeyCount)
            {
                PnpDiag.ReportError(
                    $"{apiLabel} key count {requiredCount} exceeds limit {CfgMgr32Limits.MaxDevicePropertyKeyCount}");
                return Array.Empty<DEVPROPKEY>();
            }

            DEVPROPKEY[] devpropkeys = new DEVPROPKEY[requiredCount];
            uint inOutCount = (uint)devpropkeys.Length;

            cr = nativeGetPropertyKeys(id, devpropkeys, ref inOutCount);

            if (cr != CONFIGRET.CR_SUCCESS || inOutCount == 0)
            {
                // theoretically size could have changed since query, but unlikely.
                PnpDiag.ReportError($"{apiLabel} retrieval error: {cr}, count: {inOutCount}");
                return Array.Empty<DEVPROPKEY>();
            }

            if (inOutCount != (uint)devpropkeys.Length)
            {
                PnpDiag.ReportError($"{apiLabel} returned keyCount {inOutCount} does not match array length {devpropkeys.Length}");
                return Array.Empty<DEVPROPKEY>();
            }

            return devpropkeys;
        }
    }
}
