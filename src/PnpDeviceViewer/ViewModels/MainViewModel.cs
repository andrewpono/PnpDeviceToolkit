using Anp.PnpDeviceDiscovery;
using Anp.PnpDeviceDiscovery.Diagnostics;
using Anp.PnpDeviceViewer.Models;
using Anp.PnpDeviceViewer.Services;
using Denxorz.ObservableCollectionWithAddRange;
using MvvmHelpers;
using MvvmHelpers.Commands;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;


namespace Anp.PnpDeviceViewer.ViewModels
{
    public partial class MainViewModel : BaseViewModel, IDisposable
    {
        private readonly ISettingsService _settingsService;
        private readonly IWindowManager _windowManager;
        private readonly IFileService _fileService;
        private readonly IDispatcherService _dispatcherService;
        private readonly IDeviceListExportService _exportService;
        private readonly PnpDeviceWatcher _pnpWatcher;

        // Arbitrary limits for log entries
        private const int _minLogEntriesLimit = 0;
        private const int _maxLogEntriesLimit = 500;
        private const int _defaultMaxLogEntries = 50;

        // Tracks which items we are currently subscribed to (so we can detach reliably).
        private readonly HashSet<DeviceInterfaceClassItem> _diClassSubscribedItems =
            new HashSet<DeviceInterfaceClassItem>();

        // Optional: suppress expensive SetupWatcher churn during bulk operations (Reset, etc.)
        private bool _isUpdatingDiClasses;

        // Prevent handler work during shutdown/dispose path.
        private bool _isShuttingDown;

        // Two-way selection sync re-entrancy guard
        private bool _isSelectionSyncInProgress;

        // Cache for InstanceId comparisons
        private static readonly StringComparer InstanceIdComparer = StringComparer.OrdinalIgnoreCase;

        // Device Tree node index for fast lookup
        private IReadOnlyDictionary<string, DeviceTreeNode> _deviceTreeIndex;

        // Stored so it can be unsubscribed in Dispose()
        private readonly PropertyChangedEventHandler _propertyChangedHandler;

        #region Data Collections
        // List of Device Interface Classes (GUIDs) to monitor/enumerate
        public ObservableCollection<DeviceInterfaceClassItem> DiClassList { get; private set; }

        // Device presence filter options: present, all installed, etc.
        public ObservableCollection<DevicePresenceFilter> DevicePresenceFilters { get; } = 
            new ObservableCollection<DevicePresenceFilter>();

        // Column filter toggles for showing/hiding columns in the data grid
        public ObservableCollection<ColumnFilterToggle> ColumnFilters { get; } =
            new ObservableCollection<ColumnFilterToggle>();

        // ObservableCollection does not support AddRange, so use a custom collection
        // MvvmHelpers ObservableRangeCollection throws on addrange if bound to UI.
        public ObservableCollectionWithAddRange<DeviceInfoRecord> DeviceList { get; private set; }

        // Device tree roots.
        // Do not initialize here as package may not be extracted yet.
        public ObservableCollectionWithAddRange<DeviceTreeNode> DeviceTreeRoots { get; }

        public ObservableCollection<PnpError> LogEntries { get;} =
            new ObservableCollection<PnpError>();
        #endregion Data Collections

        #region Bindable Properties
        private string _pathFilterText = "";
        public string PathFilterText
        {
            get => _pathFilterText;
            set => SetProperty(ref _pathFilterText, value, onChanged: () =>
            {
                if (_pnpWatcher != null)
                    _pnpWatcher.DevicePathFilter = value;
            });
        }

        private bool _isWatcherEnabled;
        public bool IsWatcherEnabled
        {
            get => _isWatcherEnabled;
            set => SetProperty(ref _isWatcherEnabled, value, onChanged: () => SetupWatcher(value));
        }

        private bool _isAutoClearEnabled;
        public bool IsAutoClearEnabled
        {
            get => _isAutoClearEnabled;
            set => SetProperty(ref _isAutoClearEnabled, value);
        }

        private bool _isAllClassesEnabled;
        public bool IsAllClassesEnabled
        {
            get => _isAllClassesEnabled;
            set => SetProperty(ref _isAllClassesEnabled, value, onChanged: () => SetupWatcher(IsWatcherEnabled));
        }

        private bool _isDeviceTreeEnabled = true;
        public bool IsDeviceTreeEnabled
        {
            get => _isDeviceTreeEnabled;
            set => SetProperty(ref _isDeviceTreeEnabled, value, onChanged: () => OnDeviceTreeEnabledChanged());
        }

        private bool _isLogEnabled = false;
        public bool IsLogEnabled
        {
            get => _isLogEnabled;
            set => SetProperty(ref _isLogEnabled, value);
        }

        private string _statusText = "Ready";
        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        private DeviceInfoRecord _selectedDevice;
        public DeviceInfoRecord SelectedDevice
        {
            get => _selectedDevice;
            set => SetProperty(ref _selectedDevice, value, onChanged: () => SelectTreeNode(value));
        }

        private DevicePresenceFilter _selectedDevicePresence = DevicePresenceFilter.Present;
        public DevicePresenceFilter SelectedDevicePresence
        {
            get => _selectedDevicePresence;
            set => SetProperty(ref _selectedDevicePresence, value);
        }

        private DeviceTreeNode _selectedTreeNode;
        public DeviceTreeNode SelectedTreeNode
        {
            get => _selectedTreeNode;
            set => SetProperty(ref _selectedTreeNode, value, onChanged: () => SelectDeviceFromTreeNode(value));
        }

        private int _maxLogEntries = _defaultMaxLogEntries;
        public int MaxLogEntries
        {
            get => _maxLogEntries;
            set => SetProperty(ref _maxLogEntries, value, onChanged: () =>
                TrimCollectionToMaxSize(LogEntries, value), 
                validateValue: (_, v) => v >= _minLogEntriesLimit && v <= _maxLogEntriesLimit);
        }
        #endregion Bindable Properties

        #region Commands
        public AsyncCommand GetDevicesCommand { get; }
        public Command ResetDiClassesCommand { get; }
        public Command ClearDeviceListCommand { get; }
        public Command ClearLogCommand { get; }
        public Command SaveAsCommand { get; }
        public Command CheckAllDiClassesCommand { get; }
        public Command UncheckAllDiClassesCommand { get; }
        public Command EditDiClassesCommand { get; }
        public Command GetAllDiClassesCommand { get; }
        public Command ShowDescriptorsCommand { get; }
        public Command ShowPropertiesCommand { get; }
        public Command OpenSettingsFileLocationCommand { get; }
        #endregion Commands

        // Parameterless constructor required for design-time support
        public MainViewModel() 
            : this(new SettingsService(), 
                  new WindowManager(), 
                  new FileService(), 
                  new DispatcherService(),
                  new DeviceListExportService(),
                  string.Empty,
                  true)
        {
        }

        public MainViewModel(
            ISettingsService settingsService, 
            IWindowManager windowManager, 
            IFileService fileService, 
            IDispatcherService dispatcherService,
            IDeviceListExportService exportService,
            string infoVersion = "",
            bool isDesignMode = false)
        {
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _windowManager = windowManager ?? throw new ArgumentNullException(nameof(windowManager));
            _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
            _dispatcherService = dispatcherService ?? throw new ArgumentNullException(nameof(dispatcherService));
            _exportService = exportService ?? throw new ArgumentNullException(nameof(exportService));
            _propertyChangedHandler = (s, e) => UpdateCommandStatus();

            // get app version for title
            string versionPart = string.IsNullOrWhiteSpace(infoVersion) ? "" : $" v{infoVersion}";
            Title = $"Plug-And-Play Device Viewer{versionPart}";

            foreach (DevicePresenceFilter dp in Enum.GetValues(typeof(DevicePresenceFilter)))
            {
                // order so present is first
                DevicePresenceFilters.Insert(0, dp);
            }

            DeviceList = new ObservableCollectionWithAddRange<DeviceInfoRecord>();
            DeviceTreeRoots = new ObservableCollectionWithAddRange<DeviceTreeNode>();

            // Prevent running watcher and other logic in design mode
            if (isDesignMode)
                return;

            LoadAppSettingsIntoFields();

            // Attach/detach subscriptions for per-item DI Class changes (enable/disable)
            WireDiClassList();

            // Commands
            GetDevicesCommand = new AsyncCommand(GetDevicesAsync, _=> IsNotBusy, HandleException);
            ResetDiClassesCommand = new Command(ResetDiClassesList, _=> IsNotBusy);
            ClearDeviceListCommand = new Command(ClearDeviceList, _=> DeviceList.Any());
            ClearLogCommand = new Command(ClearLog, _=> LogEntries.Any());
            SaveAsCommand = new Command(SaveAs, _=> DeviceList.Any());
            CheckAllDiClassesCommand = new Command(() => SetAllDiClasses(true));
            UncheckAllDiClassesCommand = new Command(() => SetAllDiClasses(false));
            EditDiClassesCommand = new Command(EditDiClasses, _=> IsNotBusy);
            GetAllDiClassesCommand = new Command(GetAllDiClasses, _=> IsNotBusy);
            ShowDescriptorsCommand = new Command(ShowDescriptors, CanShowDescriptors);
            ShowPropertiesCommand = new Command(ShowProperties, ()=> SelectedDevice != null);     
            OpenSettingsFileLocationCommand = new Command(OpenSettingsFileLocation);

            PnpDiag.Error += PnpDiag_Error;

            // Initialize PnP Watcher
            _pnpWatcher = new PnpDeviceWatcher { DevicePathFilter = PathFilterText };
            _pnpWatcher.DeviceArrived += OnDeviceArrived;
            _pnpWatcher.DeviceRemoved += OnDeviceRemoved;

            SetupWatcher(IsWatcherEnabled);

            // Watch for property changes to update command status
            PropertyChanged += _propertyChangedHandler;
        }

        #region Event Handlers
        private void DiClassList_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            // Handle removes
            if (e.OldItems != null)
            {
                foreach (var obj in e.OldItems)
                {
                    DetachDiClassItem(obj as DeviceInterfaceClassItem);
                }
            }

            // Handle adds
            if (e.NewItems != null)
            {
                foreach (var obj in e.NewItems)
                {
                    AttachDiClassItem(obj as DeviceInterfaceClassItem);
                }
            }

            // Handle Reset (ObservableCollection.Clear() raises Reset with no OldItems)
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                foreach (var item in _diClassSubscribedItems.ToList())
                {
                    DetachDiClassItem(item);
                }

                _diClassSubscribedItems.Clear();

                if (sender is IEnumerable<DeviceInterfaceClassItem> current)
                {
                    foreach (var item in current)
                    {
                        AttachDiClassItem(item);
                    }
                }
            }

            // list edits should re-register watchers, but avoid doing it repeatedly
            // during bulk updates / shutdown.
            if (_isShuttingDown || _isUpdatingDiClasses)
                return;

            SetupWatcher(IsWatcherEnabled);
        }

        private void OnDiClassEnabledChanged(object sender, EventArgs e)
        {
            if (_isShuttingDown || !IsWatcherEnabled || _pnpWatcher == null)
                return;

            // When "watch all classes" is enabled, per-item toggles should NOT try to adjust watchers
            // (SetupWatcher registers Guid.Empty in that mode).
            if (IsAllClassesEnabled)
                return;

            if (!(sender is DeviceInterfaceClassItem diClassItem))
                return;

            // Protect against Guid.Empty being used as an item value (it is your sentinel for "all").
            if (diClassItem.Guid == Guid.Empty)
            {
                SetupWatcher(true);
                return;
            }

            // De-dup logic:
            // - Only Start Watching when this di class transitions from 0 enabled entries to 1 enabled entry.
            // - Only Stop Watching when this di class transitions from 1+ enabled entries to 0.
            int enabledCountForGuid = DiClassList.Count(x => x.IsEnabled && x.Guid == diClassItem.Guid);

            if (diClassItem.IsEnabled)
            {
                bool becameEnabledFirstTime = enabledCountForGuid == 1;
                if (becameEnabledFirstTime)
                {
                    _pnpWatcher.StartWatching(diClassItem.Guid);
                    StatusText = $"Started watching for Device Interface Class {diClassItem.Name} ({diClassItem.Guid})";
                }
                else
                {
                    StatusText = $"Device Interface Class {diClassItem.Name} ({diClassItem.Guid}) is already being watched.";
                }
            }
            else
            {
                bool becameDisabledLastTime = enabledCountForGuid == 0;
                if (becameDisabledLastTime)
                {
                    _pnpWatcher.StopWatching(diClassItem.Guid);
                    StatusText = $"Stopped watching for Device Interface Class {diClassItem.Name} ({diClassItem.Guid})";
                }
                else
                {
                    StatusText = $"Kept watching {diClassItem.Guid} because another entry is still enabled.";
                }
            }
        }

        private void OnDeviceTreeEnabledChanged()
        {
            RebuildDeviceTree(preserveSelection: true);
        }

        private void OnDeviceArrived(object sender, PnpDeviceInfo e)
        {
            _dispatcherService.BeginInvoke(() =>
            {
                DeviceList.Add(new DeviceInfoRecord(e, PnpEventType.Arrived));
                StatusText = $"{e.DisplayName} arrived.";
            });
        }

        private void OnDeviceRemoved(object sender, PnpDeviceInfo e)
        {
            _dispatcherService.BeginInvoke(() =>
            {
                DeviceList.Add(new DeviceInfoRecord(e, PnpEventType.Removed));
                StatusText = $"{e.DisplayName} removed.";
            });
        }

        private void PnpDiag_Error(object sender, PnpError e)
        {
            if (_isShuttingDown || e == null || !IsLogEnabled || MaxLogEntries <= 0)
                return;

            // Capture flags on the calling thread; re-check inside BeginInvoke to guard against
            // a concurrent Dispose() that sets _isShuttingDown between the check above and
            // the actual execution on the UI thread.
            bool isShuttingDown = _isShuttingDown;
            int maxLogEntries = MaxLogEntries;

            _dispatcherService.BeginInvoke(() =>
            {
                if (isShuttingDown || maxLogEntries <= 0)
                    return;

                LogEntries.Add(e);
                TrimCollectionToMaxSize(LogEntries, maxLogEntries);
                ClearLogCommand.RaiseCanExecuteChanged();
            });

            //if (Debugger.IsAttached) Debugger.Break();
        }

        #endregion Event Handlers

        private async Task GetDevicesAsync()
        {
            if (IsBusy) 
                return;
            IsBusy = true;
            UpdateCommandStatus();
            StatusText = "Enumerating devices...";

            if (IsAutoClearEnabled)
            {
                DeviceList.Clear();
            }

            DateTime start = DateTime.Now;

            List<DeviceInfoRecord> pnpDevices = new List<DeviceInfoRecord>();

            await Task.Run(() =>
            {
                var enabledGuids = DiClassList.Where(g => g.IsEnabled).Select(g => g.Guid);
                var guids = IsAllClassesEnabled ? new Guid[] { Guid.Empty } : enabledGuids;

                foreach (var guid in guids)
                {
                    var deviceInfos = PnpDeviceEnumerator.EnumerateDevices(guid, SelectedDevicePresence, PathFilterText);

                    foreach (var deviceInfo in deviceInfos)
                    {
                        pnpDevices.Add(new DeviceInfoRecord(deviceInfo, PnpEventType.Enumerated));
                    }
                }
            });

            TimeSpan duration = DateTime.Now - start;
            StatusText = $"Enumerated {pnpDevices.Count} {SelectedDevicePresence} devices in {(int)duration.TotalMilliseconds}ms";
            
            DeviceList.AddRange(pnpDevices);

            RebuildDeviceTree(preserveSelection: true);

            IsBusy = false;
            UpdateCommandStatus();

            //throw new Exception("test exception"); // for testing exception handling
        }

        #region Private Helpers
        private void UpdateCommandStatus()
        {
            GetDevicesCommand.RaiseCanExecuteChanged();
            ResetDiClassesCommand.RaiseCanExecuteChanged();
            ClearDeviceListCommand.RaiseCanExecuteChanged();
            ClearLogCommand.RaiseCanExecuteChanged();
            SaveAsCommand.RaiseCanExecuteChanged();
            EditDiClassesCommand.RaiseCanExecuteChanged();
            GetAllDiClassesCommand.RaiseCanExecuteChanged();
            ShowDescriptorsCommand.RaiseCanExecuteChanged();
            ShowPropertiesCommand.RaiseCanExecuteChanged();
        }

        private void HandleException(Exception ex)
        {
            // Handle exceptions in a user-friendly way
            _dispatcherService.Invoke(() =>
            {
                StatusText = $"Error: {ex.Message}";
                _windowManager.ShowDialog(
                    new TextDisplayViewModel("Error", ex.ToString())
                );
            });
        }

        private bool CanShowDescriptors()
        {
            return SelectedDevice != null
                && !string.IsNullOrEmpty(SelectedDevice.DeviceInfo.ParentInstanceId)
                && SelectedDevice.DeviceInfo.EnumeratorName == "USB";
        }

        private void SetupWatcher(bool enable)
        {
            if (_pnpWatcher == null)
            {
                return;
            }

            _pnpWatcher.StopWatching();

            if (!enable)
            {
                StatusText = "PnP Watcher is disabled.";
                return;
            }

            if (IsAllClassesEnabled)
            {
                // Register for all classes if enabled
                _pnpWatcher.StartWatching(Guid.Empty);
                StatusText = "Watching all Device Interface Classes.";
                return;
            }

            // ToList prevents double enumeration
            var enabledGuids = DiClassList
                .Where(x => x.IsEnabled)
                .Select(x => x.Guid)
                .Distinct()
                .ToList();

            foreach (var guid in enabledGuids)
            {
                _pnpWatcher.StartWatching(guid);
            }

            StatusText = $"{enabledGuids.Count} Device Interface Classes registered for notifications.";
        }

        private void ClearDeviceList(object param)
        {
            DeviceList.Clear();
            SelectedDevice = null;
            RebuildDeviceTree(preserveSelection: false);
            StatusText = "Device list cleared.";
        }

        private void ClearLog(object param)
        {
            LogEntries.Clear();
            ClearLogCommand.RaiseCanExecuteChanged();
            StatusText = "Log cleared.";
        }

        private void InitializeColumnFilters(IList<ColumnFilterSetting> savedToggles)
        {
            ColumnFilters.Clear();

            var properties = TypeDescriptor.GetProperties(typeof(DeviceInfoRecord))
                .Cast<PropertyDescriptor>()
                .Where(p => p != null && p.IsBrowsable)
                //.Select(p => p.Name)
                .ToList();

            // Normalize saved states into a dictionary (handles duplicates safely: last wins)
            Dictionary<string, bool> savedMap = null;
            if (savedToggles != null && savedToggles.Count > 0)
            {
                savedMap = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                foreach (var s in savedToggles)
                {
                    if (s == null || string.IsNullOrWhiteSpace(s.ColumnName))
                        continue;

                    savedMap[s.ColumnName] = s.IsVisible;
                }
            }

            foreach (var property in properties)
            {
                bool isVisible = true;

                if (savedMap != null && savedMap.TryGetValue(property.Name, out var vis))
                    isVisible = vis;

                ColumnFilters.Add(new ColumnFilterToggle
                {
                    ColumnName = property.Name,
                    IsVisible = isVisible
                });
            }
        }

        // Creates a collection of named DI classes out of the hard-coded default list of DI classes.
        private ObservableCollection<DeviceInterfaceClassItem> GetDefaultDiClasses()
        {
            var defaultDiClasses = DeviceInterfaceClasses.CommonlyUsed
                .Select(kvp => new DeviceInterfaceClassItem { Name = kvp.Key, Guid = kvp.Value, IsEnabled = true })
                .ToList();
            return new ObservableCollection<DeviceInterfaceClassItem>(defaultDiClasses);
        }

        private void TrimCollectionToMaxSize<T>(ObservableCollection<T> collection, int maxSize)
        {
            if (collection == null || maxSize < 0)
                return;

            while (collection.Count > maxSize)
            {
                collection.RemoveAt(0);
            }
        }

        private void RebuildDeviceTree(bool preserveSelection = true)
        {
            // When tree is disabled: clear tree + index, but do not clear SelectedDevice (grid selection).
            if (!IsDeviceTreeEnabled)
            {
                _isSelectionSyncInProgress = true;
                try
                {
                    _deviceTreeIndex = null;
                    SelectedTreeNode = null;
                    DeviceTreeRoots.Clear();
                }
                finally
                {
                    _isSelectionSyncInProgress = false;
                }
                return;
            }

            // Decide what we want selected after rebuild.
            string instanceIdToSelect = null;
            if (preserveSelection)
            {
                instanceIdToSelect =
                    SelectedDevice?.DeviceInfo?.InstanceId
                    ?? SelectedTreeNode?.InfoRecord?.DeviceInfo?.InstanceId
                    ?? SelectedTreeNode?.InstanceId;
            }

            _isSelectionSyncInProgress = true;

            try
            {
                var roots = DeviceTreeBuilder.Build(DeviceList, out IReadOnlyDictionary<string, DeviceTreeNode> index);

                _deviceTreeIndex = index;

                DeviceTreeRoots.ClearAndAddRange(roots);

                if (!string.IsNullOrWhiteSpace(instanceIdToSelect)
                    && _deviceTreeIndex != null
                    && _deviceTreeIndex.TryGetValue(instanceIdToSelect, out var node))
                {
                    SelectedTreeNode = node;
                }
                else
                {
                    SelectedTreeNode = null;
                }
            }
            finally
            {
                _isSelectionSyncInProgress = false;
            }
        }
        #endregion Private Helpers

        #region Menu
        private void SetAllDiClasses(bool isEnabled)
        {
            foreach (var diClass in DiClassList)
            {
                diClass.IsEnabled = isEnabled;
            }
            string action = isEnabled ? "Started" : "Stopped";
            StatusText = $"{action} watching for all Device Interface Classes";
        }

        private void EditDiClasses(object param)
        {
            using (var diClassEditorViewModel = new DiClassEditorViewModel(DiClassList))
            {
                _windowManager.ShowDialog(diClassEditorViewModel);
            }

            // After the dialog is closed, changes are already reflected in Di classes collection.
            // Re-register the watchers and update status.
            SetupWatcher(IsWatcherEnabled);
            StatusText = "Device Interface Class list updated.";
        }

        private void ResetDiClassesList(object param)
        {
            if (!_windowManager.ShowConfirmationDialog(
                "Are you sure you want to reset the Device Interface Classes list to the default?",
                "Confirm Reset"))
            {
                return;
            }

            //var defaultGuids = SettingsService.GetDefaultDiClasses();
            var defaultGuids = GetDefaultDiClasses();

            _isUpdatingDiClasses = true;

            try
            {
                DiClassList.Clear();

                foreach (var diClass in defaultGuids)
                {
                    DiClassList.Add(diClass);
                }
            }
            finally
            {
                _isUpdatingDiClasses = false;
            }

            StatusText = "Device Interface Classes list has been reset to defaults.";
            SetupWatcher(IsWatcherEnabled);
        }

        private void GetAllDiClasses(object param)
        {
            // Materialize all available DI classes collection to a list, avoid double enumeration.
            var allClasses = PnpDeviceEnumerator.EnumerateInterfaceClasses().ToList();
            if (!allClasses.Any())
            {
                StatusText = "No Device Interface Classes found.";
                return;
            }
            var text = string.Join(Environment.NewLine, allClasses.Select(c => $"{c}"));
            var vm = new TextDisplayViewModel("All Available Device Interface Classes", text);
            _windowManager.ShowDialog(vm);
        }

        private void ShowDescriptors()
        {
            if (SelectedDevice == null) 
                return;

            var vm = new UsbDescriptorsViewModel(_fileService, _dispatcherService);
            vm.InitializeWithDevice(SelectedDevice.DeviceInfo);
            _windowManager.ShowWindow(vm);
        }

        private void ShowProperties()
        {
            if (SelectedDevice == null)
                return;

            var vm = new TextDisplayViewModel(
                $"Properties of {SelectedDevice.DeviceInfo.Description}",
                SelectedDevice.DeviceInfo.ToString()
            );

            _windowManager.ShowWindow(vm);
        }

        private void OpenSettingsFileLocation()
        {
            if (!_settingsService.TryOpenSettingsDirectory())
            {
                StatusText = "Error opening Settings file location.";
            }
        }
        #endregion Menu

        #region Device Interface Class List Wiring / Unwiring
        private void WireDiClassList()
        {
            if (DiClassList == null)
                return;

            DiClassList.CollectionChanged += DiClassList_CollectionChanged;

            // Attach to all existing items (important for initial load from settings)
            foreach (var item in DiClassList)
            {
                AttachDiClassItem(item);
            }
        }

        private void UnwireDiClassList()
        {
            if (DiClassList == null)
                return;

            DiClassList.CollectionChanged -= DiClassList_CollectionChanged;

            // Detach from everything we ever attached to (handles Clear() -> Reset too).
            foreach (var item in _diClassSubscribedItems.ToList())
            {
                DetachDiClassItem(item);
            }
            _diClassSubscribedItems.Clear();
        }

        private void AttachDiClassItem(DeviceInterfaceClassItem item)
        {
            // Avoid double-subscribe.
            if (item == null || _diClassSubscribedItems.Contains(item))
                return;

            item.PropertyChanged += DiClassItem_PropertyChanged;
            _diClassSubscribedItems.Add(item);
        }

        private void DetachDiClassItem(DeviceInterfaceClassItem item)
        {
            if (item == null || !_diClassSubscribedItems.Contains(item))
                return;

            item.PropertyChanged -= DiClassItem_PropertyChanged;
            _diClassSubscribedItems.Remove(item);
        }

        private void DiClassItem_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(DeviceInterfaceClassItem.IsEnabled))
            {
                OnDiClassEnabledChanged(sender, EventArgs.Empty);
            }
        }
        #endregion Device Interface Class List Wiring / Unwiring

        #region IDisposable Support
        public void Dispose()
        {
            // Set shutdown flag first so any in-flight event callbacks bail out immediately.
            _isShuttingDown = true;

            // Stop accepting new events
            if (_pnpWatcher != null)
            {
                _pnpWatcher.DeviceArrived -= OnDeviceArrived;
                _pnpWatcher.DeviceRemoved -= OnDeviceRemoved;

                if (IsWatcherEnabled)
                {
                    _pnpWatcher.StopWatching();
                }
            }

            PnpDiag.Error -= PnpDiag_Error;
            PropertyChanged -= _propertyChangedHandler;

            try
            {
                // detach collection change + per-item handlers
                UnwireDiClassList();

                // Save all settings
                SaveAppSettingsFromFields();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error during Dispose/save settings: {ex}");
            }

            _pnpWatcher?.Dispose();
        }
        #endregion IDisposable Support
    }
}
