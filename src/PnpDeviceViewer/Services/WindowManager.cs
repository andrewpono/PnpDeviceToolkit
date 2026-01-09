using System;
using System.Windows;


namespace Anp.PnpDeviceViewer.Services
{
    public class WindowManager : IWindowManager
    {
        private readonly IWindowRegistry _windowRegistry;

        // Keeps design-time / older code working.
        public WindowManager()
            : this(new WindowRegistry())
        {
        }

        public WindowManager(IWindowRegistry windowRegistry)
        {
            _windowRegistry = windowRegistry ?? throw new ArgumentNullException(nameof(windowRegistry));
        }

        public void ShowWindow(object viewModel)
        {
            var win = CreateWindow(viewModel);
            win.Show();
        }

        public bool? ShowDialog(object viewModel)
        {
            var win = CreateWindow(viewModel);
            return win.ShowDialog();
        }

        public bool ShowConfirmationDialog(string message, string caption)
        {
            var dialogResult = MessageBox.Show(
                message,
                caption,
                MessageBoxButton.OKCancel,
                MessageBoxImage.Question);

            return dialogResult == MessageBoxResult.OK;
        }

        private Window CreateWindow(object viewModel)
        {
            if (viewModel == null)
                throw new ArgumentNullException(nameof(viewModel));

            // Delegate VM->Window selection to the registry
            var window = _windowRegistry.CreateWindow(viewModel);

            // Set DataContext and Owner (same behavior as before, but null-safe)
            window.DataContext = viewModel;

            var app = Application.Current;
            if (app != null && app.MainWindow != null && !ReferenceEquals(app.MainWindow, window))
            {
                window.Owner = app.MainWindow;
                window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else if (window.WindowStartupLocation == WindowStartupLocation.Manual)
            {
                // Reasonable fallback if Owner isn't available (e.g., early startup)
                window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            return window;
        }
    }
}
