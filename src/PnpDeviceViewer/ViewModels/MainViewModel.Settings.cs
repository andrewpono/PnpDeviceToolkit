using Anp.PnpDeviceViewer.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;


namespace Anp.PnpDeviceViewer.ViewModels
{
    public partial class MainViewModel
    {
        private void LoadAppSettingsIntoFields()
        {
            var appSettings = _settingsService.Load();
            if (appSettings == null)
                return;

            // Assign backing fields directly to avoid triggering side-effects during construction.
            _pathFilterText = appSettings.PathFilterText ?? string.Empty;
            _isWatcherEnabled = appSettings.IsWatcherEnabled;
            _isAutoClearEnabled = appSettings.IsAutoClearEnabled;
            _isAllClassesEnabled = appSettings.IsAllClassesEnabled;
            _isDeviceTreeEnabled = appSettings.IsDeviceTreeEnabled;
            _isLogEnabled = appSettings.IsLogEnabled;
            _maxLogEntries = Math.Min(Math.Max(appSettings.MaxLogEntries, 0), _maxLogEntriesLimit);

            // Column filters: build from reflection but restore saved states from file.
            InitializeColumnFilters(appSettings.ColumnFilters);

            // DI class list: map DTO -> ViewModel type for runtime UI binding.
            if (appSettings.DiClassList != null && appSettings.DiClassList.Count > 0)
            {
                DiClassList = new ObservableCollection<DeviceInterfaceClassItem>(
                    appSettings.DiClassList.Select(x => new DeviceInterfaceClassItem
                    {
                        Name = x.Name,
                        Guid = x.Guid,
                        IsEnabled = x.IsEnabled
                    }));
            }
            else
            {
                DiClassList = GetDefaultDiClasses();
            }
        }

        private void SaveAppSettingsFromFields()
        {
            var settings = new AppSettings
            {
                IsWatcherEnabled = IsWatcherEnabled,
                IsAutoClearEnabled = IsAutoClearEnabled,
                IsAllClassesEnabled = IsAllClassesEnabled,
                IsDeviceTreeEnabled = IsDeviceTreeEnabled,
                IsLogEnabled = IsLogEnabled,
                PathFilterText = PathFilterText ?? string.Empty,
                MaxLogEntries = MaxLogEntries,

                // Persist DTOs only (no UI wiring / PropertyChanged handlers in persisted state)
                DiClassList = (DiClassList ?? new ObservableCollection<DeviceInterfaceClassItem>())
                    .Select(x => new DeviceInterfaceClassSetting
                    {
                        Name = x.Name,
                        Guid = x.Guid,
                        IsEnabled = x.IsEnabled
                    })
                    .ToList(),

                ColumnFilters = (ColumnFilters ?? new ObservableCollection<ColumnFilterToggle>())
                    .Select(x => new ColumnFilterSetting
                    {
                        ColumnName = x.ColumnName,
                        IsVisible = x.IsVisible
                    })
                    .ToList()
            };

            _settingsService.Save(settings);
        }
    }
}
