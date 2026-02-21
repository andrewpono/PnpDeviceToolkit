using MvvmHelpers;
using MvvmHelpers.Commands;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;


namespace Anp.PnpDeviceViewer.ViewModels
{
    public class DiClassEditorViewModel : BaseViewModel, IDisposable
    {
        public ObservableCollection<DeviceInterfaceClassItem> DeviceInterfaceClasses { get; }

        private DeviceInterfaceClassItem _selectedDeviceInterfaceClass;
        public DeviceInterfaceClassItem SelectedDeviceInterfaceClass
        {
            get => _selectedDeviceInterfaceClass;
            set => SetProperty(ref _selectedDeviceInterfaceClass, value);
        }

        public Command AddDiClassCommand { get; }
        public Command RemoveDiClassCommand { get; }

        private readonly PropertyChangedEventHandler _propertyChangedHandler;

        public DiClassEditorViewModel() : this(new ObservableCollection<DeviceInterfaceClassItem>())
        {
        }

        public DiClassEditorViewModel(ObservableCollection<DeviceInterfaceClassItem> deviceInterfaceClasses)
        {
            Title = "Device Interface Classes Editor";
            DeviceInterfaceClasses = deviceInterfaceClasses;

            AddDiClassCommand = new Command(AddDeviceInterfaceClass);
            RemoveDiClassCommand = new Command(RemoveDeviceInterfaceClass, () => SelectedDeviceInterfaceClass != null);

            _propertyChangedHandler = (s, e) =>
            {
                if (e.PropertyName == nameof(SelectedDeviceInterfaceClass))
                    RemoveDiClassCommand.RaiseCanExecuteChanged();
            };
            PropertyChanged += _propertyChangedHandler;
        }

        private void AddDeviceInterfaceClass()
        {
            var newDeviceInterfaceClass = new DeviceInterfaceClassItem
            {
                Name = "New Device Interface Class",
                // Make it obviously a placeholder GUID
                Guid = new Guid(new  string('f', 32)),
                IsEnabled = true
            };
            DeviceInterfaceClasses.Add(newDeviceInterfaceClass);
            SelectedDeviceInterfaceClass = newDeviceInterfaceClass;
        }

        private void RemoveDeviceInterfaceClass()
        {
            if (SelectedDeviceInterfaceClass != null)
            {
                DeviceInterfaceClasses.Remove(SelectedDeviceInterfaceClass);
            }
        }

        /// <summary>
        /// Unsubscribes the internal <see cref="INotifyPropertyChanged.PropertyChanged"/> handler.
        /// Should be called when the owning window is closed.
        /// </summary>
        public void Dispose()
        {
            PropertyChanged -= _propertyChangedHandler;
        }
    }
}
