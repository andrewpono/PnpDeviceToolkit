using Anp.PnpDeviceViewer.ViewModels;
using Anp.PnpDeviceViewer.Views;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Anp.PnpDeviceViewer.Services
{
    /// <summary>
    /// Central registry of ViewModel -> Window factories.
    /// Keeps window mapping out of WindowManager and out of App.xaml.cs.
    /// </summary>
    public sealed class WindowRegistry : IWindowRegistry
    {
        private readonly Dictionary<Type, Func<object, Window>> _factories
            = new Dictionary<Type, Func<object, Window>>();

        public WindowRegistry()
        {
            RegisterDefaults();
        }

        private void RegisterDefaults()
        {
            // VM -> Window mappings
            Register<DiClassEditorViewModel>(_ => new DiClassEditorWindow());
            Register<UsbDescriptorsViewModel>(_ => new UsbDescriptorsWindow());

            // VM -> dynamically built window
            Register<TextDisplayViewModel>(CreateGenericTextWindow);
        }

        public void Register(Type viewModelType, Func<object, Window> factory)
        {
            if (viewModelType == null) 
                throw new ArgumentNullException(nameof(viewModelType));

            // Overwrite is intentional (lets App override mappings if desired).
            _factories[viewModelType] = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public void Register<TViewModel>(Func<TViewModel, Window> factory)
        {
            if (factory == null) 
                throw new ArgumentNullException(nameof(factory));

            Register(typeof(TViewModel), vm => factory((TViewModel)vm));
        }

        public bool TryCreateWindow(object viewModel, out Window window)
        {
            if (viewModel == null)
            {
                window = null;
                return false;
            }

            var vmType = viewModel.GetType();

            if (!TryGetFactory(vmType, out Func<object, Window> factory))
            {
                window = null;
                return false;
            }

            window = factory(viewModel);
            return window != null;
        }

        public Window CreateWindow(object viewModel)
        {
            if (viewModel == null) 
                throw new ArgumentNullException(nameof(viewModel));

            if (TryCreateWindow(viewModel, out Window window))
                return window;

            throw new ArgumentException(
                $"No window registered for ViewModel: {viewModel.GetType().Name}",
                nameof(viewModel));
        }

        private bool TryGetFactory(Type vmType, out Func<object, Window> factory)
        {
            // Exact match
            if (_factories.TryGetValue(vmType, out factory))
                return true;

            // Base-type match (helps if a ViewModel is later subclassed)
            var t = vmType.BaseType;
            while (t != null)
            {
                if (_factories.TryGetValue(t, out factory))
                    return true;

                t = t.BaseType;
            }

            // Interface match (optional, but harmless)
            var interfaces = vmType.GetInterfaces();
            for (int i = 0; i < interfaces.Length; i++)
            {
                if (_factories.TryGetValue(interfaces[i], out factory))
                    return true;
            }

            factory = null;
            return false;
        }

        // Helper to create generic text windows.
        // Reads vm.Title and vm.TextContent directly (not via DataContext binding) because the
        // window is created before WindowManager sets DataContext, and these values are immutable.
        private static Window CreateGenericTextWindow(TextDisplayViewModel vm)
        {
            if (vm == null)
                throw new ArgumentNullException(nameof(vm));

            var window = new Window
            {
                Title = vm.Title,
                Width = 500,
                Height = 500,
                WindowStyle = WindowStyle.ToolWindow,
                ShowInTaskbar = false,
                SizeToContent = SizeToContent.Manual
            };

            var textBox = new TextBox
            {
                Text = vm.TextContent,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                IsReadOnly = true,
                Margin = new Thickness(10),
                // TextWrapping = TextWrapping.Wrap
            };

            window.Content = textBox;
            return window;
        }
    }
}
