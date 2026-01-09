using MvvmHelpers;
using System;

namespace Anp.PnpDeviceViewer.ViewModels
{
    /// <summary>
    /// Represents a device interface class with a name, GUID and an enabled state.
    /// </summary>
    public class DeviceInterfaceClassItem : ObservableObject
    {
        private string _name = string.Empty;
        private Guid _guid;
        private bool _isEnabled;

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public Guid Guid
        {
            get => _guid;
            set => SetProperty(ref _guid, value);
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            set => SetProperty(ref _isEnabled, value);
        }
    }
}