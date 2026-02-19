using Anp.PnpDeviceDiscovery.Diagnostics;
using Anp.PnpDeviceDiscovery.Interop;
using Anp.PnpDeviceDiscovery.Parsing;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using static Anp.PnpDeviceDiscovery.Interop.NativeMethods;


namespace Anp.PnpDeviceDiscovery
{
    /// <summary>
    /// Provides static methods for enumerating Plug and Play (PnP) device interfaces and interface class GUIDs
    /// registered on the system.
    /// </summary>
    /// <remarks>This class offers utilities for querying device interface information using Windows
    /// Configuration Manager APIs. All methods return results as lazy enumerations, allowing efficient processing of
    /// large device sets. Methods may throw exceptions if underlying system API calls fail. This class is intended for
    /// scenarios such as device discovery, diagnostics, or development tools that require access to device interface
    /// metadata.</remarks>
    public static class PnpDeviceEnumerator
    {
        /// <summary>
        /// Enumerates Plug and Play device interfaces for a specified device interface class GUID, 
        /// filtering by device presence and device path substring.
        /// </summary>
        /// <remarks>Duplicate device interfaces are removed from the results. Enumeration may include
        /// devices that are not currently present if the presence filter allows it. 
        /// This method may throw a <see cref="Win32Exception"/> if the underlying system API call fails.</remarks>
        /// <param name="interfaceClassGuid">The device interface class GUID to enumerate. 
        /// Specify <see cref="Guid.Empty"/> or omit to enumerate all device interface classes.</param>
        /// <param name="presenceFilter">A value that determines whether to include 
        /// only currently present device interfaces or all ever installed interfaces.</param>
        /// <param name="devicePathFilter">A substring to filter device paths. Only device interfaces whose device path 
        /// contains this string are included. If null, empty or whitespace, no filtering is applied.</param>
        /// <returns>An enumerable collection of <see cref="PnpDeviceInfo"/> objects representing the matching device interfaces.
        /// The collection may be empty if no devices match the criteria. Enumeration is performed lazily.</returns>
        /// <exception cref="Win32Exception">Thrown if the underlying API call fails.</exception>
        public static IEnumerable<PnpDeviceInfo> EnumerateDevices(Guid interfaceClassGuid = default,
                                                    DevicePresenceFilter presenceFilter = DevicePresenceFilter.Present,
                                                    string devicePathFilter = default)
        {
            // https://learn.microsoft.com/en-us/windows-hardware/drivers/install/porting-from-setupapi-to-CfgMgr32

            // Use a HashSet to avoid duplicates when the same symbolic link shows
            // up under multiple GUIDs (rare but possible on some bus drivers).
            var devicePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // Build the set of interface-class GUIDs to walk.
            // default (empty) GUID means "all classes", avoids nullable type.
            // Guid.Empty is a common sentinel in .NET for “unspecified / special mode”.
            IEnumerable<Guid> classGuids = (interfaceClassGuid == default)
                ? EnumerateInterfaceClasses()
                : new[] { interfaceClassGuid };

            foreach (Guid classGuid in classGuids)
            {
                Guid cachedGuid = classGuid; // allow passing as a ref parameter
                // obtain required buffer size (in TCHARs, including the double null terminator).
                var cr = CM_Get_Device_Interface_List_Size(
                    out uint charCount,
                    ref cachedGuid,
                    null,
                    (uint)presenceFilter);

                // class exists but has no instances (or phantom only when Present)
                if (cr == CONFIGRET.CR_NO_SUCH_VALUE || charCount == 0)
                    continue;

                ThrowOnCfgError(cr, nameof(CM_Get_Device_Interface_List_Size));

                // Sanity cap (characters).
                if (charCount > CfgMgr32Limits.MaxDeviceInterfaceListChars)
                {
                    PnpDiag.ReportError(
                        $"{nameof(CM_Get_Device_Interface_List_Size)} returned charCount {charCount} " +
                        $"exceeding limit {CfgMgr32Limits.MaxDeviceInterfaceListChars} for class {cachedGuid}");
                    continue;
                }

                // Allocate buffer (char count for Unicode build)
                var buffer = new char[charCount];

                // retrieve the MULTI_SZ list.
                cr = CM_Get_Device_Interface_List(
                    ref cachedGuid,
                    null,
                    buffer,
                    (uint)buffer.Length,
                    (uint)presenceFilter);

                ThrowOnCfgError(cr, nameof(CM_Get_Device_Interface_List));

                // Parse the MULTI_SZ buffer into individual device paths.
                // Should not be nulls or empty strings, but be defensive.
                var paths = DevicePropertyParser.SplitMultiSz(buffer).Where(p => !string.IsNullOrWhiteSpace(p));

                foreach (var path in paths)
                {
                    if (!string.IsNullOrWhiteSpace(devicePathFilter)
                        && path.IndexOf(devicePathFilter, StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    if (devicePaths.Add(path)) // dedupe
                        yield return PnpDeviceInfoFactory.Create(path);
                }
            }
        }

        /// <summary>
        /// Enumerates all interface class GUIDs registered on the system.
        /// </summary>
        /// <remarks>This method is primarily intended for development or diagnostic scenarios. 
        /// The enumeration reflects the current state of the system at the time of iteration. 
        /// The method may throw an exception if the underlying system API call fails.</remarks>
        /// <returns>An enumerable collection of <see cref="Guid"/> values representing the interface class GUIDs 
        /// present on the system. Enumeration is performed lazily as the collection is iterated.</returns>
        /// <exception cref="Win32Exception">Thrown if the underlying API call fails.</exception>
        public static IEnumerable<Guid> EnumerateInterfaceClasses()
        {
            // Use checked arithmetic to detect overflow in case of a bug.
            for (uint i = 0; ; i = checked(i + 1))
            {
                var cr = CM_Enumerate_Classes(i, out Guid g);
                //Diagnostics.PnpDiag.Debug($"Enumerated class {g} with result {cr}");
                if (cr == CONFIGRET.CR_SUCCESS)
                    yield return g;
                else if (cr == CONFIGRET.CR_NO_SUCH_VALUE)
                    break;
                else if (cr == CONFIGRET.CR_INVALID_DATA)
                    // skip bad slot. ulFlags defaults to CM_ENUMERATE_CLASSES_INTERFACE,
                    // older OS builds can produce CR_INVALID_DATA with this flag,
                    // but lib won't work on those anyway.
                    continue;
                ThrowOnCfgError(cr, nameof(CM_Enumerate_Classes));
            }
        }
    }
}
