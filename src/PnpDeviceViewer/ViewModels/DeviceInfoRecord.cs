using Anp.PnpDeviceDiscovery;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;


namespace Anp.PnpDeviceViewer.ViewModels
{
    /// <summary>
    /// A record representing a PnP device info + event metadata.
    /// Uses composition (DeviceInfo) and a TypeDescriptionProvider to "flatten"
    /// PnpDeviceInfo properties for WPF DataGrid auto-columns + export.
    /// </summary>
    [TypeDescriptionProvider(typeof(DeviceInfoRecordTypeDescriptionProvider))]
    public sealed class DeviceInfoRecord
    {
        public DeviceInfoRecord(PnpDeviceInfo deviceInfo, PnpEventType eventType)
        {
            DeviceInfo = deviceInfo ?? throw new ArgumentNullException(nameof(deviceInfo));
            EventType = eventType;
            TimeStamp = DateTime.Now;
        }

        public DateTime TimeStamp { get; }

        public PnpEventType EventType { get; }

        // The underlying DTO. Hidden from auto-generated columns in favor of flattened properties.
        [Browsable(false)]
        public PnpDeviceInfo DeviceInfo { get; }

        public override string ToString()
        {
            // Produce the same flattened view that the DataGrid/export sees.
            var props = TypeDescriptor.GetProperties(typeof(DeviceInfoRecord))
                .Cast<PropertyDescriptor>()
                .Where(p => p != null && p.IsBrowsable);

            var sb = new StringBuilder();
            foreach (var p in props)
            {
                object value;
                try
                {
                    value = p.GetValue(this);
                }
                catch (Exception ex)
                {
                    value = "<error: " + ex.Message + ">";
                }

                sb.Append(p.Name)
                  .Append(": ")
                  .Append(value ?? string.Empty)
                  .AppendLine();
            }
            return sb.ToString();
        }
    }

    public enum PnpEventType
    {
        None,
        Enumerated,
        Arrived,
        Removed
    }

    #region TypeDescriptionProvider and related classes
    /// <summary>
    /// Provides a custom type descriptor so DeviceInfoRecord exposes:
    /// - Its own browsable properties (EventType, Timestamp, etc.)
    /// - Plus all browsable PnpDeviceInfo properties "flattened" onto DeviceInfoRecord
    /// This makes WPF DataGrid AutoGenerateColumns and TypeDescriptor-based code see a flat record.
    /// </summary>
    internal sealed class DeviceInfoRecordTypeDescriptionProvider : TypeDescriptionProvider
    {
        // Cache the descriptor instance.
        private ICustomTypeDescriptor _cached;

        // IMPORTANT: chain to the *current* provider at time of construction (before AddProvider).
        public DeviceInfoRecordTypeDescriptionProvider()
            : base(TypeDescriptor.GetProvider(typeof(DeviceInfoRecord)))
        {
        }

        public override ICustomTypeDescriptor GetTypeDescriptor(Type objectType, object instance)
        {
            if (_cached != null) 
                return _cached;
            _cached = new DeviceInfoRecordTypeDescriptor(base.GetTypeDescriptor(objectType, instance));
            return _cached;
        }
    }

    internal sealed class DeviceInfoRecordTypeDescriptor : CustomTypeDescriptor
    {
        private static readonly PropertyDescriptor[] Forwarders = CreateForwarders();

        // Cache for the most common case:
        // WPF often effectively wants "browsable" properties.
        private PropertyDescriptorCollection _cachedBrowsable;

        // IMPORTANT: chain to parent
        public DeviceInfoRecordTypeDescriptor(ICustomTypeDescriptor parent)
            : base(parent) { }

        // Required for GUI frameworks that call the parameterless version.
        public override PropertyDescriptorCollection GetProperties()
        {
            return GetProperties(null);
        }

        public override PropertyDescriptorCollection GetProperties(Attribute[] attributes)
        {
            // Treat null/empty as "give me browsable stuff".
            // Also treat [Browsable(true)] as equivalent to the default.
            // Non-browsable properties are not requested here so we optimize for the real use case.
            if (IsDefaultBrowsableRequest(attributes))
            {
                if (_cachedBrowsable == null)
                    _cachedBrowsable = BuildFiltered(p => p.IsBrowsable);

                return _cachedBrowsable;
            }

            // For any other filter set, evaluate it explicitly.
            return BuildFiltered(p => MatchesAll(p, attributes));
        }

        private static bool IsDefaultBrowsableRequest(Attribute[] attributes)
        {
            if (attributes == null || attributes.Length == 0)
                return true;

            return attributes.Length == 1 &&
                   attributes[0] is BrowsableAttribute b &&
                   b.Browsable;
        }

        private PropertyDescriptorCollection BuildFiltered(Func<PropertyDescriptor, bool> include)
        {
            var list = new List<PropertyDescriptor>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            // Get base properties. Ignore incoming attribute filter
            // as properties that are implicitly browsable may not be returned by filtered call.
            // Filter manually below.
            foreach (PropertyDescriptor p in base.GetProperties())
            {
                AppendToList(p);
            }

            foreach (var p in Forwarders)
            {
                AppendToList(p);
            }

            return new PropertyDescriptorCollection(list.ToArray(), readOnly: true);

            void AppendToList(PropertyDescriptor p)
            {
                if (p == null || !include(p))
                    return;

                if (seen.Add(p.Name))
                    list.Add(p);
            }
        }

        private static bool MatchesAll(PropertyDescriptor p, Attribute[] attributes)
        {
            if (attributes == null || attributes.Length == 0)
                return p.IsBrowsable;

            for (int i = 0; i < attributes.Length; i++)
            {
                var a = attributes[i];

                if (a is BrowsableAttribute b)
                {
                    if (p.IsBrowsable != b.Browsable)
                        return false;
                    continue;
                }

                // Generic attribute matching
                if (!p.Attributes.Contains(a))
                    return false;
            }

            return true;
        }

        private static PropertyDescriptor[] CreateForwarders()
        {
            return typeof(PnpDeviceInfo)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(pi => pi.CanRead && pi.GetIndexParameters().Length == 0)
                .Select(pi => (PropertyDescriptor)new PnpDeviceInfoForwardingPropertyDescriptor(pi))
                .ToArray();
        }
    }

    internal sealed class PnpDeviceInfoForwardingPropertyDescriptor : PropertyDescriptor
    {
        private readonly PropertyInfo _sourceProperty;

        private readonly Func<PnpDeviceInfo, object> _getter;

        public PnpDeviceInfoForwardingPropertyDescriptor(PropertyInfo sourceProperty)
            : base(sourceProperty.Name, BuildAttributes(sourceProperty))
        {
            _sourceProperty = sourceProperty ?? throw new ArgumentNullException(nameof(sourceProperty));
            
            // Precompile getter for performance
            _getter = CreateGetter(sourceProperty);
            Debug.Assert(_getter != null, "Getter compilation should never return null");
        }

        private static Func<PnpDeviceInfo, object> CreateGetter(PropertyInfo propertyInfo)
        {
            var instanceParam = Expression.Parameter(typeof(PnpDeviceInfo), "instance");
            var propertyAccess = Expression.Property(instanceParam, propertyInfo);
            var convertToObject = Expression.Convert(propertyAccess, typeof(object));
            var lambda = Expression.Lambda<Func<PnpDeviceInfo, object>>(convertToObject, instanceParam);
            return lambda.Compile();
        }

        // The object this descriptor will be attached to
        public override Type ComponentType => typeof(DeviceInfoRecord);

        public override bool IsReadOnly => true;

        public override Type PropertyType => _sourceProperty.PropertyType;

        public override bool CanResetValue(object component) => false;

        public override object GetValue(object component)
        {
            if (!(component is DeviceInfoRecord record) || record.DeviceInfo == null)
                return null;

            try
            {
                return _getter(record.DeviceInfo);
            }
            catch
            {
                // Keep the grid alive even if some getter throws.
                return null;
            }
        }

        public override void ResetValue(object component) { }

        // Treat flattened DTO values as read-only snapshots.
        public override void SetValue(object component, object value) { }

        public override bool ShouldSerializeValue(object component) => false;

        private static Attribute[] BuildAttributes(PropertyInfo sourceProperty)
        {
            // Copy attributes (DisplayName, Description, Browsable, etc.) from PnpDeviceInfo props if present
            var attrs = sourceProperty
                .GetCustomAttributes(true)
                .OfType<Attribute>()
                .ToList();

            // Ensure browsable unless explicitly disabled
            if (!attrs.OfType<BrowsableAttribute>().Any())
                attrs.Add(BrowsableAttribute.Yes);

            // Mark read-only so WPF doesn't try to generate editing UI
            if (!attrs.OfType<ReadOnlyAttribute>().Any())
                attrs.Add(ReadOnlyAttribute.Yes);

            return attrs.ToArray();
        }
    }
    #endregion
}
