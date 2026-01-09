using Anp.PnpDeviceViewer.ViewModels;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;


namespace Anp.PnpDeviceViewer.Services
{
    public class DeviceListExportService : IDeviceListExportService
    {
        public string GenerateExportContent(IEnumerable<DeviceInfoRecord> devices, bool isCsv)
        {
            // Get browsable properties from the wrapper/provider
            var props = TypeDescriptor.GetProperties(typeof(DeviceInfoRecord))
                .Cast<PropertyDescriptor>()
                .Where(p => p != null && p.IsBrowsable)
                .ToList();

            if (props.Count == 0 || devices == null)
                return string.Empty;

            var sb = new StringBuilder();

            if (isCsv)
            {
                // Header
                for (int i = 0; i < props.Count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(CsvEscape(props[i].Name));
                }
                sb.AppendLine();

                // Rows
                foreach (var item in devices)
                {
                    for (int i = 0; i < props.Count; i++)
                    {
                        if (i > 0) sb.Append(',');

                        var prop = props[i];
                        object raw = prop.GetValue(item);
                        string formatted = FormatExportValue(prop, raw);

                        sb.Append(CsvEscape(formatted));
                    }
                    sb.AppendLine();
                }
            }
            else
            {
                // Text format
                int maxHeaderLength = props.Max(p => p.Name.Length);
                foreach (var item in devices)
                {
                    foreach (var prop in props)
                    {
                        sb.Append(prop.Name.PadRight(maxHeaderLength + 2));
                        object raw = prop.GetValue(item);
                        sb.AppendLine(FormatExportValue(prop, raw));
                    }
                    sb.AppendLine(new string('=', 70));
                }
            }

            return sb.ToString();
        }

        private static string FormatExportValue(PropertyDescriptor prop, object value)
        {
            if (value == null) return string.Empty;

            Type type = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

            // Hex formatting for specific types (VID/PID/etc often ushort)
            if (type == typeof(ushort))
                return string.Format(CultureInfo.InvariantCulture, "0x{0:x4}", (ushort)value);

            if (type == typeof(DateTime))
                return ((DateTime)value).ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);

            return value is IFormattable formattable
                ? formattable.ToString(null, CultureInfo.InvariantCulture)
                : value.ToString();
        }

        private static string CsvEscape(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            bool mustQuote = text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0;
            if (!mustQuote) return text;

            return $"\"{text.Replace("\"", "\"\"")}\"";
        }
    }
}
