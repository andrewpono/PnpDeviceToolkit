using System;
using System.Windows;


namespace Anp.PnpDeviceViewer.Services
{
    public interface IWindowRegistry
    {
        /// <summary>Registers a Window factory for a ViewModel type.</summary>
        void Register(Type viewModelType, Func<object, Window> factory);

        /// <summary>Registers a Window factory for a ViewModel type.</summary>
        void Register<TViewModel>(Func<TViewModel, Window> factory);

        /// <summary>Creates a Window for the given ViewModel; returns false if not registered.</summary>
        bool TryCreateWindow(object viewModel, out Window window);

        /// <summary>Creates a Window for the given ViewModel; throws if not registered.</summary>
        Window CreateWindow(object viewModel);
    }
}
