using Anp.PnpDeviceViewer.Services;
using Anp.PnpDeviceViewer.ViewModels;
using RestoreWindowPlace;
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;


namespace Anp.PnpDeviceViewer
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private MainViewModel _mainViewModel;
        public WindowPlace WindowPlace { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            // ensure the Application object is ready before custom logic executes
            base.OnStartup(e);

            try
            {
                // Use the same settings directory as SettingsService
                var settingsDir = SettingsService.GetDefaultSettingsPath();

                if (!string.IsNullOrEmpty(settingsDir))
                {
                    var fileName = Path.Combine(settingsDir, "WindowPlace.xml");
                    WindowPlace = new WindowPlace(fileName)
                    {
                        // behavior when window is snapped:
                        // true: Save snapped position,
                        // false(default): Save original position before snapped
                        IsSavingSnappedPositionEnabled = true
                    };
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to initialize WindowPlace: {ex}");
                // Keep going; app still starts without persisted window placement.
                WindowPlace = null;
            }

            // Composition root: construct services + VM + main window here
            ISettingsService settingsService = new SettingsService();
            IWindowRegistry windowRegistry = new WindowRegistry();
            IWindowManager windowManager = new WindowManager(windowRegistry);
            IFileService fileService = new FileService();
            IDispatcherService dispatcherService = new DispatcherService();
            IDeviceListExportService deviceListExportService = new DeviceListExportService();

            _mainViewModel = new MainViewModel(
                settingsService,
                windowManager,
                fileService,
                dispatcherService,
                deviceListExportService,
                GetInfoVersion());

            var mainWindow = new MainWindow
            {
                DataContext = _mainViewModel
            };

            MainWindow = mainWindow;
            mainWindow.Show();
        }

        private string GetInfoVersion()
        {
            return Assembly
                .GetEntryAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
                .InformationalVersion;
        }

        protected override void OnExit(ExitEventArgs e)
        {
            WindowPlace?.Save();

            // Ensure ViewModel is disposed and settings saved
            if (_mainViewModel is IDisposable disposableVm)
            {
                try
                {
                    disposableVm.Dispose();
                }
                finally
                {
                    _mainViewModel = null;
                }
            }

            base.OnExit(e);
        }
    }
}
