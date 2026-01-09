using Anp.UsbDeviceDescriptors.Descriptors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Anp.UsbDeviceDescriptors.Formatting
{
    internal static class DescriptorsFormatter
    {
        private const string defaultNameValueSeparator = ":";
        private static readonly string defaultFieldSeparator = Environment.NewLine;
        private static readonly string descriptorSeparator = new string('-', 60);
        // Cache regex for performance. Keeps acronyms intact (“USB”).
        private static readonly Regex pascalSplit = new Regex("(?<=[a-z])([A-Z])", RegexOptions.Compiled);

        internal static string Format(UsbDescriptorSet descriptorSet)
        {
            StringBuilder sb = new StringBuilder();

            if (descriptorSet.DeviceDescriptor.Length > 0)
            {
                AppendDescriptor(sb, descriptorSet.DeviceDescriptor);
                // append strings if available
                AppendRows(sb, descriptorSet);
            }

            if (descriptorSet.Configurations.Any())
            {
                foreach (var config in descriptorSet.Configurations)
                {
                    Format(config, sb);
                }
            }

            return sb.ToString();
        }

        internal static string Format(DeviceConfiguration config, StringBuilder sb = default)
        {
            if (sb == null)
                sb = new StringBuilder();

            AppendDescriptor(sb, config.ConfigurationDescriptor,
                config.ConfigurationDescriptor.ConfigurationValue.ToString());
            AppendRows(sb, config);

            if (config.RawDescriptors.Count > 0)
            {
                foreach (var rawDescr in config.RawDescriptors)
                {
                    AppendDescriptor(sb, rawDescr);
                }
            }

            if (config.Interfaces.Count > 0)
            {
                foreach (var iFace in config.Interfaces)
                {
                    Format(iFace, sb);
                }
            }
            return sb.ToString();
        }

        internal static string Format(DeviceInterface iFace, StringBuilder sb = default)
        {
            if (sb == null)
                sb = new StringBuilder();

            AppendDescriptor(sb, iFace.InterfaceDescriptor,
                $"{iFace.InterfaceDescriptor.InterfaceNumber}-{iFace.InterfaceDescriptor.AlternateSetting}");
            AppendRows(sb, iFace);

            if (iFace.EndpointDescriptors.Count > 0)
            {
                foreach (var epDescr in iFace.EndpointDescriptors)
                {
                    AppendDescriptor(sb, epDescr, $"{epDescr.TransferType}-0x{epDescr.EndpointAddress:X2}");
                }
            }
            if (iFace.RawDescriptors.Count > 0)
            {
                foreach (var rawDescr in iFace.RawDescriptors)
                {
                    AppendDescriptor(sb, rawDescr);
                }
            }
            return sb.ToString();
        }

        internal static string ToJoinedString(this INameValueProvider rowProvider, string nameValueSeparator, string fieldSeparator)
        {
            var sb = new StringBuilder();
            foreach (KeyValuePair<string, string> kv in rowProvider.GetNameValuePairs())
            {
                sb.Append(kv.Key).Append(nameValueSeparator).Append(kv.Value).Append(fieldSeparator);
            }
            return sb.ToString();
        }

        internal static string ToJoinedString(this INameValueProvider rowProvider)
            => rowProvider.ToJoinedString(defaultNameValueSeparator, defaultFieldSeparator);

        private static void AppendDescriptor(StringBuilder sb, INameValueProvider descriptor, string id = "")
        {
            var t = descriptor.GetType();

            // split PascalCase class name for readability
            var header = pascalSplit.Replace(t.Name, " $1");

            sb.AppendLine(descriptorSeparator).Append(header).Append(" ").AppendLine(id).AppendLine(descriptorSeparator);

            AppendRows(sb, descriptor);
        }

        private static void AppendRows(StringBuilder sb, INameValueProvider rowProvider)
        {
            var rows = rowProvider.GetNameValuePairs().ToList();

            if (rows.Count == 0)
                return;

            foreach (var kv in rows)
            {
                sb.Append(kv.Key.Trim().PadRight(22))
                  .Append(kv.Value) // don't trim values, may contain spaces.
                  .AppendLine();
            }
            sb.AppendLine();
        }
    }
}
