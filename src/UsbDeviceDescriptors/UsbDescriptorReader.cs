using Anp.UsbDeviceDescriptors.Diagnostics;
using Anp.UsbDeviceDescriptors.DeviceIo;
using Anp.UsbDeviceDescriptors.Parsing;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;


namespace Anp.UsbDeviceDescriptors
{
    /// <summary>
    /// Provides methods for reading USB descriptors from devices connected to a USB hub.
    /// </summary>
    /// <remarks>This class includes methods to retrieve various USB descriptors 
    /// and supported language IDs for devices connected to a specified USB hub port.</remarks>
    public static class UsbDescriptorReader
    {
        /// <summary>
        /// Gets the string descriptor for the specified USB device
        /// from its parent node device ID and port number.
        /// </summary>
        /// <param name="parentNodeId">Parent node (USB hub) Device Instance ID.
        /// Also accepts parent node symbolic name (\??\...) or device path (\\?\...).</param>
        /// <param name="portIndex">1-based port index (bus address) of the USB device on the parent bus.</param>
        /// <param name="stringIndex">Index of the string to get, specified in the Ixxx descriptor parameter</param>
        /// <param name="langId">Language ID to use, default is English.</param>
        /// <returns>
        /// The parsed <see cref="StringDescriptor"/>. Check <see cref="StringDescriptor.HasLengthMismatch"/>
        /// and <see cref="StringDescriptor.DiagnosticNote"/> if the firmware may report an incorrect
        /// <c>bLength</c> value; a mismatch is also logged via <see cref="UsbDiag.Error"/>.
        /// </returns>
        /// <remarks>String descriptors may not be available if the device is in low power state (not D0).</remarks>
        /// <exception cref="ArgumentException">Thrown if the <paramref name="parentNodeId"/> is empty or invalid.</exception>
        /// <exception cref="Win32Exception">Win32 error when the device cannot be opened.</exception>
        /// <exception cref="InvalidOperationException">Thrown if descriptor data is empty or invalid.</exception>
        public static StringDescriptor GetStringDescriptor(string parentNodeId, uint portIndex,
            byte stringIndex, ushort langId = 0x409)
        {
            if (string.IsNullOrWhiteSpace(parentNodeId))
                throw new ArgumentException("Parent ID cannot be empty.", nameof(parentNodeId));

            if (portIndex == 0)
                throw new ArgumentOutOfRangeException(nameof(portIndex),
                    "USB hub port indexes are 1-based (>= 1).");

            if (stringIndex == 0)
                throw new ArgumentOutOfRangeException(nameof(stringIndex), "Index must be a non-zero byte.");

            using (var io = UsbDeviceIo.Open(parentNodeId))
                return ReadStringDescriptorCore(io, portIndex, stringIndex, langId);
        }

        /// <summary>
        /// Gets the supported Language IDs for the specified device 
        /// from its parent node device ID and port number.
        /// These may be used to get string descriptors for the device.
        /// </summary>
        /// <param name="parentNodeId">Parent node (USB hub) Device Instance ID.
        /// Also accepts parent node symbolic name (\??\...) or device path (\\?\...).</param>
        /// <param name="portIndex">1-based port index (bus address) of the USB device on the parent bus.</param>
        /// <returns>A collection of 16-bit Language IDs if any.</returns>
        /// <remarks>Language IDs may not be available if the device is in low power state (not D0).</remarks>
        /// <exception cref="ArgumentException">Thrown if the <paramref name="parentNodeId"/> is empty or invalid.</exception>
        /// <exception cref="Win32Exception">Win32 error when the device cannot be opened.</exception>
        /// <exception cref="InvalidOperationException">Thrown if a read error occurred,
        /// or device is in low power state.</exception>
        public static IEnumerable<ushort> GetSupportedLanguageIds(string parentNodeId, uint portIndex)
        {
            if (string.IsNullOrWhiteSpace(parentNodeId))
                throw new ArgumentException("Parent ID cannot be empty.", nameof(parentNodeId));

            if (portIndex == 0)
                throw new ArgumentOutOfRangeException(nameof(portIndex),
                    "USB hub port indexes are 1-based (>= 1).");

            using (var io = UsbDeviceIo.Open(parentNodeId))
            {
                // Call the IO overload, decouple from using
                return GetSupportedLanguageIds(io, portIndex).ToArray();
            }
        }

        /// <summary>
        /// Gets USB descriptors for the specified device from its parent node device ID and port number.
        /// </summary>
        /// <param name="parentNodeId">Parent node (USB hub) Device Instance ID.
        /// Also accepts parent node symbolic name (\??\...) or device path (\\?\...).</param>
        /// <param name="portIndex">1-based port index (bus address) of the USB device on the parent node bus.</param>
        /// <param name="options">Read options, default - All.</param>
        /// <param name="langId">Language ID to use, default is English.</param>
        /// <returns>UsbDeviceDescriptorSet object containing requested USB descriptors.</returns>
        /// <remarks>Strings may not be available (null) if the device is in low power state (not D0).</remarks>
        /// <exception cref="ArgumentException">Thrown if the <paramref name="parentNodeId"/> is empty or invalid.</exception>
        /// <exception cref="Win32Exception">Win32 error when the device cannot be opened.</exception>
        /// <exception cref="InvalidOperationException">Thrown if descriptor data is empty or invalid.</exception>
        public static UsbDescriptorSet GetDescriptorSet(string parentNodeId, uint portIndex,
            ReadOptions options = ReadOptions.All, ushort langId = 0x409)
        {
            if (string.IsNullOrWhiteSpace(parentNodeId))
                throw new ArgumentException("Parent ID cannot be empty.", nameof(parentNodeId));

            if (portIndex == 0)
                throw new ArgumentOutOfRangeException(nameof(portIndex),
                    "USB hub port indexes are 1-based (>= 1).");

            using (var io = UsbDeviceIo.Open(parentNodeId))
            {
                var deviceDesc = GetDescriptor<DeviceDescriptor>(io, portIndex, UsbDescriptorType.Device);

                var descriptorSet = new UsbDescriptorSet(deviceDesc);

                if (options.HasFlag(ReadOptions.Strings))
                {
                    descriptorSet.ManufacturerString = GetStringOrNull(io, portIndex, deviceDesc.IManufacturer, langId);
                    descriptorSet.ProductString = GetStringOrNull(io, portIndex, deviceDesc.IProduct, langId);
                    descriptorSet.SerialNumberString = GetStringOrNull(io, portIndex, deviceDesc.ISerialNumber, langId);
                }

                // caller requested device descriptor only, skip configurations
                if (!options.HasFlag(ReadOptions.Configurations))
                    return descriptorSet;

                foreach (var cfg in GetConfigurations(io, portIndex, deviceDesc, options, langId))
                    descriptorSet.AddConfiguration(cfg);

                return descriptorSet;
            }
        }

        // Reads all configurations for the device, including interfaces and endpoints.
        internal static IEnumerable<DeviceConfiguration> GetConfigurations(
            IUsbDeviceIo io,
            uint portIndex,
            DeviceDescriptor deviceDescriptor,
            ReadOptions options = ReadOptions.All,
            ushort langId = 0x409)
        {
            if (io == null)
                throw new ArgumentNullException(nameof(io));

            List<DeviceConfiguration> configurations = new List<DeviceConfiguration>();

            bool includeStrings = options.HasFlag(ReadOptions.Strings);

            // Iterate through every configuration defined in the device descriptor
            for (byte cfgIndex = 0; cfgIndex < deviceDescriptor.NumConfigurations; cfgIndex++)
            {
                // Config descriptor can be read as a blob,
                // but there is no way to know the blob length upfront.
                // Read the 9-byte configuration descriptor alone
                // to get the total blob length for this config.
                // May use 4KB oversized buffer instead to avoid double-read.
                var cfgDesc = GetDescriptor<ConfigurationDescriptor>(
                    io, portIndex,
                    UsbDescriptorType.Configuration,
                    cfgIndex);

                DeviceConfiguration configuration = new DeviceConfiguration(cfgDesc);

                // strings may not be available if the device is in low power state
                if (includeStrings)
                    configuration.ConfigurationString = GetStringOrNull(io, portIndex, cfgDesc.IConfiguration, langId);

                // Now that total length is known, request the configuration descriptor data blob from the device
                byte[] buffer = DescriptorDataReader.GetDescriptorData(
                    io,
                    portIndex,
                    UsbDescriptorType.Configuration,
                    cfgIndex,
                    0,
                    cfgDesc.TotalLength);

                // Failed or corrupt
                if (buffer == null || buffer.Length != cfgDesc.TotalLength)
                    throw new InvalidOperationException(
                        $"The hub returned invalid config descriptor data. Expected length: {cfgDesc.TotalLength}, " +
                        $"got: {(buffer == null ? 0 : buffer.Length)}.");

                // Split the blob into individual descriptor blocks
                IEnumerable<byte[]> blocks = DescriptorParser.SplitDescriptorBlocks(buffer);

                // Track the current interface to attach endpoints / raw blocks to
                DeviceInterface currentInterface = null;

                foreach (byte[] block in blocks)
                {
                    // must contain at least length & type
                    if (block.Length < DescriptorConstants.HeaderLength)
                        throw new InvalidOperationException($"Config descriptor block too short: {block.Length} bytes, " +
                            $"expected >{DescriptorConstants.HeaderLength}.");

                    UsbDescriptorType kind = (UsbDescriptorType)block[DescriptorConstants.TypeFieldOffset];

                    // blocks appearing before the first Interface are ignored
                    // as there is no place to attach them to anyway.
                    switch (kind)
                    {
                        case UsbDescriptorType.Configuration:
                            {
                                // already processed above. Not necessary since currentInterface
                                // is null at this point, but keep for clarity.
                                break;
                            }
                        case UsbDescriptorType.Interface:
                            {
                                var ifDesc = DescriptorParser.MarshalFromBytes<InterfaceDescriptor>(block);
                                currentInterface = new DeviceInterface(ifDesc);
                                if (includeStrings)
                                    currentInterface.InterfaceString = GetStringOrNull(io, portIndex, ifDesc.IInterface, langId);
                                // Create interface & set as “current” for subsequent endpoint / raw blocks
                                configuration.AddInterface(currentInterface);
                                break;
                            }
                        case UsbDescriptorType.Endpoint:
                            {
                                var epDesc = DescriptorParser.MarshalFromBytes<EndpointDescriptor>(block);
                                currentInterface?.AddEndpointDescriptor(epDesc); // ignore if no interface yet
                                break;
                            }
                        default:
                            {
                                // class-specific or vendor-specific descriptor
                                var rawDesc = new RawDescriptor(block);

                                // IADs or OTG descriptors belong to the configuration level
                                if (currentInterface == null)
                                {
                                    configuration.AddRawDescriptor(rawDesc);
                                }
                                else
                                    currentInterface.AddRawDescriptor(rawDesc);
                                break;
                            }
                    }
                }
                configurations.Add(configuration);
            }
            return configurations;
        }

        // Reads a single strongly-typed USB descriptor of type T from the device.
        // Not suitable for configuration descriptor blobs (length unknown upfront)
        // and not used for string descriptors (handled by ReadStringDescriptorCore / GetStringOrNull
        // which allow graceful handling of non-fatal bLength mismatches).
        private static T GetDescriptor<T>(
            IUsbDeviceIo io,
            uint portIndex,
            UsbDescriptorType descriptorType,
            byte descriptorIndex = 0,
            ushort langId = 0) where T : struct
        {
            // when reading configuration descriptor, avoid wasting USB traffic on the blob.
            // The rest of the descriptors can use max descriptor length.
            int length = descriptorType == UsbDescriptorType.Configuration
                ? DescriptorConstants.ConfigurationDescriptorLength
                : DescriptorConstants.MaxLength;

            byte[] buffer = DescriptorDataReader.GetDescriptorData(
                io,
                portIndex,
                descriptorType,
                descriptorIndex,
                langId,
                length);

            // length and type should be in each descriptor if nothing else.
            if (buffer?.Length < DescriptorConstants.HeaderLength)
                throw new InvalidOperationException($"The hub returned no usable descriptor data for " +
                    $"{descriptorType} descriptor with index {descriptorIndex}");

            // Check descriptor data length. This method is not used to read configuration blobs.
            // String descriptors may be shorter than max length, do not compare to sizeof<T>().
            if (buffer[DescriptorConstants.LengthFieldOffset] != buffer.Length)
                throw new InvalidOperationException(
                    $"Descriptor length mismatch. Expected {buffer[DescriptorConstants.LengthFieldOffset]}, " +
                    $"got {buffer.Length} for {descriptorType} with index {descriptorIndex}.");

            if (buffer[DescriptorConstants.TypeFieldOffset] != (byte)descriptorType)
                throw new InvalidOperationException(
                    $"Unexpected descriptor type. Expected 0x{(byte)descriptorType:X2}, " +
                    $"got 0x{buffer[DescriptorConstants.TypeFieldOffset]:X2}.");

            return DescriptorParser.MarshalFromBytes<T>(buffer);
        }

        // Reads the string at the given index and returns its text, or null on any failure.
        // Index 0 (language ID descriptor) is treated as "no string" and always returns null.
        // All errors are logged via UsbDiag.Error and swallowed so callers
        // (GetDescriptorSet, GetConfigurations) can continue populating the rest of the descriptor set.
        private static string GetStringOrNull(
            IUsbDeviceIo io,
            uint portIndex,
            byte index,
            ushort langId = 0x409)
        {
            if (index == 0) // 0 is reserved for the language IDs descriptor.
                return null;

            if (portIndex == 0)
                throw new ArgumentOutOfRangeException(nameof(portIndex),
                    "USB hub port indexes are 1-based (>= 1).");

            try
            {
                return ReadStringDescriptorCore(io, portIndex, index, langId).String;
            }
            catch (Win32Exception ex)
            {
                UsbDiag.ReportError($"String descriptor index {index} I/O error.", ex);
                return null;
            }
            catch (Exception ex)
            {
                UsbDiag.ReportError($"String descriptor index {index} read failed.", ex);
                return null;
            }
        }

        // Shared core used by both GetStringDescriptor (public, throws on error) and
        // GetStringOrNull (internal, swallows errors). Validates header fields and marshals
        // the buffer into a StringDescriptor. On a bLength mismatch the mismatch is logged
        // via UsbDiag.Error and parsing continues using buffer.Length as the authoritative bound,
        // because bLength is device-supplied and untrusted. Hard failures (no data, wrong type)
        // are always thrown.
        private static StringDescriptor ReadStringDescriptorCore(
            IUsbDeviceIo io,
            uint portIndex,
            byte index,
            ushort langId)
        {
            byte[] buffer = DescriptorDataReader.GetDescriptorData(
                io, portIndex, UsbDescriptorType.String, index, langId);

            if (buffer?.Length < DescriptorConstants.HeaderLength)
                throw new InvalidOperationException(
                    $"The hub returned no usable data for string descriptor index {index}.");

            byte reportedLength = buffer[DescriptorConstants.LengthFieldOffset];
            if (reportedLength != buffer.Length)
                UsbDiag.ReportError(
                    $"String descriptor index {index} length mismatch: " +
                    $"bLength={reportedLength}, returned={buffer.Length}. " +
                    $"Attempting partial read.");

            if (buffer[DescriptorConstants.TypeFieldOffset] != (byte)UsbDescriptorType.String)
                throw new InvalidOperationException(
                    $"Unexpected descriptor type for string index {index}: " +
                    $"expected 0x{(byte)UsbDescriptorType.String:X2}, " +
                    $"got 0x{buffer[DescriptorConstants.TypeFieldOffset]:X2}.");

            return DescriptorParser.MarshalFromBytes<StringDescriptor>(buffer);
        }

        // gets supported language IDs based on string descriptor index 0. Takes an open I/O object.
        private static IEnumerable<ushort> GetSupportedLanguageIds(IUsbDeviceIo io, uint portIndex)
        {
            if (portIndex == 0)
                throw new ArgumentOutOfRangeException(nameof(portIndex),
                    "USB hub port indexes are 1-based (>= 1).");

            byte[] data;

            try
            {
                // Read string descriptor with index 0, which contains language IDs.
                // Throws Win32Exception if language ID is not supported.
                data = DescriptorDataReader.GetDescriptorData(
                                         io,
                                         portIndex,
                                         UsbDescriptorType.String,
                                         0);

                // Check if the data is valid. If call worked, but data is invalid,
                // throw an exception.
                if (data == null
                    || data.Length < DescriptorConstants.HeaderLength
                    || data[DescriptorConstants.LengthFieldOffset] != data.Length
                    || data[DescriptorConstants.TypeFieldOffset] != (byte)UsbDescriptorType.String)
                    throw new InvalidOperationException("Failed to get Language IDs, invalid descriptor data: " +
                        $"length={data?.Length ?? 0}; " +
                        $"type={(data != null && data.Length > 1 ? data[DescriptorConstants.TypeFieldOffset].ToString("X2") : "N/A")}.");
            }
            catch (Win32Exception ex)
            {
                // Devices in low power state (not D0) may not return string descriptors.
                // IO control call returns "A device attached to the system is not functioning" error in this case.
                throw new InvalidOperationException("Failed to get Language IDs, device may be in low power state.", ex);
            }

            // The first two bytes are the length and type, followed by the language ID byte pairs.
            // Devices that do not support language IDs (no strings) often return 2 bytes (no IDs).
            // Return an empty collection in this case.
            for (int i = DescriptorConstants.HeaderLength; i + 1 < data.Length; i += sizeof(ushort))
            {
                yield return BitConverter.ToUInt16(data, i);
            }
        }
    }
}
