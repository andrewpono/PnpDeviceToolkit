using System;
using System.Collections.Generic;


namespace Anp.PnpDeviceViewer.Services
{
    /// <summary>
    /// Single-file persisted application settings.
    /// Uses DTO pattern for serialization of complex types.
    /// Stored via XmlSerializer in SettingsService.
    /// </summary>
    public sealed class AppSettings
    {
        // Optional versioning hook for future migrations.
        public int SchemaVersion { get; set; } = 1;

        // Scalar settings
        public bool IsWatcherEnabled { get; set; } = true;
        public bool IsAutoClearEnabled { get; set; } = true;
        public bool IsAllClassesEnabled { get; set; } = false;
        public bool IsDeviceTreeEnabled { get; set; } = true;
        public bool IsLogEnabled { get; set; } = false;
        public string PathFilterText { get; set; } = string.Empty;
        public int MaxLogEntries { get; set; } = 50;

        // Collection settings (pure DTO lists)
        public List<DeviceInterfaceClassSetting> DiClassList { get; set; } =
            new List<DeviceInterfaceClassSetting>();

        public List<ColumnFilterSetting> ColumnFilters { get; set; } =
            new List<ColumnFilterSetting>();
    }

    /// <summary>
    /// Persisted DTO for a device interface class entry.
    /// </summary>
    public sealed class DeviceInterfaceClassSetting
    {
        public string Name { get; set; }
        public Guid Guid { get; set; }
        public bool IsEnabled { get; set; }
    }

    /// <summary>
    /// Persisted DTO for a column visibility toggle.
    /// </summary>
    public sealed class ColumnFilterSetting
    {
        public string ColumnName { get; set; }
        public bool IsVisible { get; set; }
    }
}

