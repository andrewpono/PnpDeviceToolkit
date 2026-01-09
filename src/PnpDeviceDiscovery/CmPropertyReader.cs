using Anp.PnpDeviceDiscovery.Diagnostics;
using Anp.PnpDeviceDiscovery.Interop;
using Anp.PnpDeviceDiscovery.Parsing;
using System;
using static Anp.PnpDeviceDiscovery.Interop.NativeMethods;


namespace Anp.PnpDeviceDiscovery
{
    internal static class CmPropertyReader
    {
        /// <summary>
        /// Gets a device interface property value of the specified type.
        /// </summary>
        /// <typeparam name="T">Return type.</typeparam>
        /// <param name="interfacePath">PnP device interface path, e.g. "\\?\USB#VID_...".</param>
        /// <param name="key">Property key to retrieve.</param>
        /// <returns>The parsed value if found; otherwise default(T).</returns>
        internal static T GetInterfacePropertyOrDefault<T>(string interfacePath, DEVPROPKEY key) =>
            GetValueOrDefaultCore<T, string>(interfacePath,
                                             CM_Get_Device_Interface_Property,
                                             key,
                                             nameof(CM_Get_Device_Interface_Property));

        /// <summary>
        /// Gets a devnode property value of the specified type.
        /// </summary>
        /// <typeparam name="T">Return type.</typeparam>
        /// <param name="devInst">DEVINST obtained from CM_Locate_DevNode.</param>
        /// <param name="key">Property key to retrieve.</param>
        /// <returns>The parsed value if found; otherwise default(T).</returns>
        internal static T GetDevNodePropertyOrDefault<T>(uint devInst, DEVPROPKEY key) =>
            GetValueOrDefaultCore<T, uint>(devInst,
                                           CM_Get_DevNode_Property,
                                           key,
                                           nameof(CM_Get_DevNode_Property));

        /// <summary>
        /// Delegate that wraps the CM_* API call.
        /// </summary>
        /// <typeparam name="TId">Type of the API call device identifier.</typeparam>
        /// <param name="id">API call device identifier.</param>
        /// <param name="propertyKey">Property key to retrieve.</param>
        /// <param name="propType">Receives property type after the call.</param>
        /// <param name="buffer">Buffer to hold property data, or null for bufferSize query.</param>
        /// <param name="bufferSize">On input: capacity of <paramref name="buffer"/>.
        /// On output: number of elements written, or required bufferSize.</param>
        /// <returns>CR_ error code</returns>
        private delegate CONFIGRET GetPropertyProc<TId>(TId id, in DEVPROPKEY propertyKey,
            out DEVPROPTYPE propType, byte[] buffer, ref uint bufferSize);

        /// <summary>
        /// Core implementation for getting device property with a two-phase query.
        /// </summary>
        /// <typeparam name="TValue">Return type.</typeparam>
        /// <typeparam name="TId">Type of the API call device identifier.</typeparam>
        /// <param name="id">API call device identifier.</param>
        /// <param name="nativeGetProperty">Delegate that calls the underlying CM_* API.</param>
        /// <param name="propertyKey">Property key to retrieve.</param>
        /// <param name="apiLabel">Optional label used in diagnostics.
        /// if null, falls back to nativeGetProperty.Method.Name.</param>
        /// <returns>The parsed value if found; otherwise default(T).</returns>
        private static TValue GetValueOrDefaultCore<TValue, TId>(TId id,
            GetPropertyProc<TId> nativeGetProperty, DEVPROPKEY propertyKey, string apiLabel = null)
        {
            apiLabel = apiLabel ?? nativeGetProperty.Method?.Name ?? "Unknown API";

            uint requiredSize = 0;
            try
            {
                // Pass NULL + bufferSize=0 to query required buffer bufferSize (in bytes).
                CONFIGRET cr = nativeGetProperty(id, propertyKey, out DEVPROPTYPE propType, null, ref requiredSize);

                if (cr != CONFIGRET.CR_BUFFER_SMALL || requiredSize == 0)
                {
                    // property does not exist for this device, legitimate case. Reduce noise.
                    if (cr != CONFIGRET.CR_NO_SUCH_VALUE)
                        PnpDiag.ReportError($"{apiLabel} size query error: {cr}, size: {requiredSize}, key: {propertyKey}");
                    return default;
                }

                //requiredSize = int.MaxValue; // for testing oversize handling

                // Sanity cap (bytes).
                if (requiredSize > CfgMgr32Limits.MaxDevicePropertyValueBytes)
                {
                    PnpDiag.ReportError(
                        $"{apiLabel} property size {requiredSize} exceeds limit " +
                        $"{CfgMgr32Limits.MaxDevicePropertyValueBytes} bytes, key: {propertyKey}");
                    return default;
                }

                // Allocate the required buffer and retrieve the property value.
                // Since size is validated to be well below 2GB CLR object size limit, this cast is safe.
                var buffer = new byte[requiredSize];
                uint bufferSize = (uint)buffer.Length; // in: capacity, out: used bytes
                cr = nativeGetProperty(id, propertyKey, out propType, buffer, ref bufferSize);

                if (cr != CONFIGRET.CR_SUCCESS || bufferSize == 0)
                {
                    PnpDiag.ReportError($"{apiLabel} retrieval error: {cr}, size: {bufferSize}, " +
                        $"type: {propType}, key: {propertyKey}");
                    return default;
                }

                if (bufferSize != (uint)buffer.Length)
                {
                    // Defensive: should never happen if native respects capacity.
                    // Theoretically size could have changed since query, but unlikely.
                    PnpDiag.ReportError($"{apiLabel} returned size {bufferSize} does not match buffer length " +
                        $"{buffer.Length}, type: {propType}, key: {propertyKey}");
                    return default;
                }

                // For development, log the property type.
                //PnpDiag.Debug($"{name} property ({propertyKey}) type: {propType}");

                return DevicePropertyParser.Parse<TValue>(buffer, propType);
            }
            catch (Exception ex)
            {
                PnpDiag.ReportError($"{apiLabel} exception for key {propertyKey}: {ex.Message}", ex);
                return default;
            }
        }
    }
}
