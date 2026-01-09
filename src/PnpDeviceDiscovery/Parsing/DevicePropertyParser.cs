using Anp.PnpDeviceDiscovery.Diagnostics;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using static Anp.PnpDeviceDiscovery.Interop.NativeMethods;

namespace Anp.PnpDeviceDiscovery.Parsing
{
    internal static class DevicePropertyParser
    {
        // cache size of GUID structure and delimiter for MULTI_SZ strings
        private static readonly int guidByteCount = Marshal.SizeOf<Guid>();
        private static readonly char[] nullDelimiter = { '\0' };

        /// <summary>
        /// Decode a byte buffer containing a device property value to the specified type.
        /// </summary>
        /// <remarks>Type T must match the expected property type or an exception may be thrown.</remarks>
        /// <typeparam name="T">The type of the return value.</typeparam>
        /// <param name="buffer">Buffer to decode</param>
        /// <param name="propType">Optional DEVPROPTYPE of the buffer; used to verify compatibility with T.</param>
        /// <returns>Decoded value of the buffer if it can be successfully decoded; 
        /// otherwise, the default value of type <typeparamref name="T"/>.</returns>
        /// <exception cref="NotSupportedException">If type <typeparamref name="T"/> is not supported</exception>
        internal static T Parse<T>(byte[] buffer, DEVPROPTYPE propType = DEVPROPTYPE.Empty)
        {
            if (buffer == null || buffer.Length == 0)
                return default;

            Type t = typeof(T);
            // Handle nullable types by checking for underlying type (null if T is not nullable).
            // Convert to the underlying non-nullable type (if any) and then cast to T to support Nullable<T>.
            Type ut = Nullable.GetUnderlyingType(t) ?? t;

            if (propType != DEVPROPTYPE.Empty && !propType.IsCompatibleWith(ut))
            {
                PnpDiag.Debug($"Type mismatch: native={propType}, requested={typeof(T).Name}");
                if (Debugger.IsAttached)
                    Debugger.Break();
                return default;
            }

            // strings. Buffer may contain odd number of bytes, no exception is thrown, return what we have.
            if (ut == typeof(string))
                return (T)(object)Encoding.Unicode.GetString(buffer).TrimEnd('\0');

            if (ut == typeof(string[]))
                // Parse the MULTI_SZ buffer into individual strings.
                return (T)(object)SplitMultiSz(buffer);

            // raw binary
            if (ut == typeof(byte[]))
                return (T)(object)buffer;

            if (ut == typeof(bool)) // buffer guaranteed non-empty above
                return (T)(object)BitConverter.ToBoolean(buffer, 0);

            if (ut == typeof(Guid)) // GUID must be exactly 16 bytes.
                return buffer.Length == guidByteCount ? (T)(object)new Guid(buffer) : default;

            if (ut == typeof(DateTime) && propType != DEVPROPTYPE.Empty)
            {
                if (buffer.Length < sizeof(double))
                    return default;
                var baseType = GetBaseType(propType); // strip modifiers
                if (baseType == DEVPROPTYPE.FileTime)
                    return (T)(object)DateTime.FromFileTimeUtc(BitConverter.ToInt64(buffer, 0));
                if (baseType == DEVPROPTYPE.Date) // OLE Automation date
                    return (T)(object)DateTime.FromOADate(BitConverter.ToDouble(buffer, 0));
                return default;
            }

            // integers (read matching width)
            if (ut == typeof(byte))
                return (T)(object)buffer[0];

            if (ut == typeof(sbyte))
                return (T)(object)unchecked((sbyte)buffer[0]);

            if (ut == typeof(ushort))
                return buffer.Length >= sizeof(ushort) ? (T)(object)BitConverter.ToUInt16(buffer, 0) : default;

            if (ut == typeof(short))
                return buffer.Length >= sizeof(short) ? (T)(object)BitConverter.ToInt16(buffer, 0) : default;

            if (ut == typeof(uint))
                return buffer.Length >= sizeof(uint) ? (T)(object)BitConverter.ToUInt32(buffer, 0) : default;

            if (ut == typeof(int))
                return buffer.Length >= sizeof(int) ? (T)(object)BitConverter.ToInt32(buffer, 0) : default;

            if (ut == typeof(ulong))
                return buffer.Length >= sizeof(ulong) ? (T)(object)BitConverter.ToUInt64(buffer, 0) : default;

            if (ut == typeof(long))
                return buffer.Length >= sizeof(long) ? (T)(object)BitConverter.ToInt64(buffer, 0) : default;

            throw new NotSupportedException($"Type {t} is not supported for data decoding.");
        }

        /// <summary>
        /// Split a MULTI_SZ byte buffer into individual Unicode strings by null-terminator.
        /// </summary>
        /// <param name="buffer">Byte array to split.</param>
        /// <returns>Collection of strings on success or an empty collection.</returns>
        internal static string[] SplitMultiSz(byte[] buffer)
        {
            if (buffer == null || buffer.Length == 0)
                return Array.Empty<string>();
            return SplitMultiSz(Encoding.Unicode.GetString(buffer));
        }

        /// <summary>
        /// Split a MULTI_SZ char buffer into individual Unicode strings by null-terminator.
        /// </summary>
        /// <param name="buffer">Char array to split.</param>
        /// <returns>Collection of strings on success or an empty collection.</returns>
        internal static string[] SplitMultiSz(char[] buffer)
        {
            if (buffer == null || buffer.Length == 0)
                return Array.Empty<string>();
            return SplitMultiSz(new string(buffer));
        }

        // Split a MULTI_SZ string into individual strings.
        private static string[] SplitMultiSz(string multiSz)
        {
            if (string.IsNullOrEmpty(multiSz))
                return Array.Empty<string>();
            return multiSz.Split(nullDelimiter, StringSplitOptions.RemoveEmptyEntries);
        }

        // Check if a DEVPROPTYPE is compatible with a target type.
        private static bool IsCompatibleWith(this DEVPROPTYPE nativeType, Type targetType)
        {
            var baseNativeType = GetBaseType(nativeType); // strip LIST/ARRAY modifiers
            if (targetType == typeof(string))
                return baseNativeType == DEVPROPTYPE.String || baseNativeType == DEVPROPTYPE.StringIndirect;
            // arrays/lists, test native type
            if (targetType == typeof(string[]))
                return nativeType == DEVPROPTYPE.StringList;
            if (targetType == typeof(byte[]))
                return nativeType == DEVPROPTYPE.Binary;
            // special types
            if (targetType == typeof(bool))
                return baseNativeType == DEVPROPTYPE.Boolean;
            if (targetType == typeof(Guid))
                return baseNativeType == DEVPROPTYPE.Guid;
            if (targetType == typeof(DateTime))
                return baseNativeType == DEVPROPTYPE.FileTime || baseNativeType == DEVPROPTYPE.Date;
            // numeric types
            if (targetType == typeof(sbyte))
                return baseNativeType == DEVPROPTYPE.SByte;
            if (targetType == typeof(byte))
                return baseNativeType == DEVPROPTYPE.Byte;
            if (targetType == typeof(ushort))
                return baseNativeType == DEVPROPTYPE.UInt16;
            if (targetType == typeof(short))
                return baseNativeType == DEVPROPTYPE.Int16;
            if (targetType == typeof(uint))
                return baseNativeType == DEVPROPTYPE.UInt32;
            if (targetType == typeof(int))
                return baseNativeType == DEVPROPTYPE.Int32;
            if (targetType == typeof(ulong))
                return baseNativeType == DEVPROPTYPE.UInt64;
            if (targetType == typeof(long))
                return baseNativeType == DEVPROPTYPE.Int64;
            // permissive by default
            return true;
        }
    }
}
