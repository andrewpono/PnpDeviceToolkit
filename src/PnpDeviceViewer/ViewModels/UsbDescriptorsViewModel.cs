using Anp.PnpDeviceDiscovery;
using Anp.PnpDeviceViewer.Services;
using Anp.UsbDeviceDescriptors;
using Denxorz.ObservableCollectionWithAddRange;
using MvvmHelpers;
using MvvmHelpers.Commands;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;


namespace Anp.PnpDeviceViewer.ViewModels
{
    public class UsbDescriptorsViewModel : BaseViewModel
    {
        private readonly IFileService _fileService;
        private readonly IDispatcherService _dispatcherService;

        private PnpDeviceInfo _deviceInfo;
        private UsbDescriptorSet _descriptorSet;


        public ObservableRangeCollection<DescriptorTreeNode> RootNodes { get; } 
            = new ObservableRangeCollection<DescriptorTreeNode>();

        public ObservableCollectionWithAddRange<NamedValueViewModel> DescriptorFields { get; }
            = new ObservableCollectionWithAddRange<NamedValueViewModel>();

        DescriptorTreeNode _selectedDescriptor;
        public DescriptorTreeNode SelectedDescriptor
        {
            get => _selectedDescriptor;
            set => SetProperty(ref _selectedDescriptor, value, onChanged: () => PopulateFieldsViewModel(value));
        }

        string _statusMessage;
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public Command SaveAsCommand { get; }
        public Command GetLangIdsCommand { get; }
        public Command GetStringCommand { get; }

        public UsbDescriptorsViewModel()
            : this(new FileService(), new DispatcherService())
        {
        }

        public UsbDescriptorsViewModel(IFileService fileService, IDispatcherService dispatcherService)
        {
            _fileService = fileService ?? throw new ArgumentNullException(nameof(fileService));
            _dispatcherService = dispatcherService ?? throw new ArgumentNullException(nameof(dispatcherService));
            SaveAsCommand = new Command(SaveAs, _ => _descriptorSet != null);
            GetLangIdsCommand = new Command(GetLangIds, _ => _descriptorSet != null);
            GetStringCommand = new Command(GetString, _ => _descriptorSet != null);
        }

        /// <summary>
        /// Accepts the device info from which descriptors should be shown and populates the tree.
        /// </summary>
        public void InitializeWithDevice(PnpDeviceInfo deviceInfo)
        {
            _deviceInfo = deviceInfo ?? throw new ArgumentNullException(nameof(deviceInfo));
            Task.Run(() => LoadDescriptorsFromDeviceAsync(deviceInfo));
            SaveAsCommand.RaiseCanExecuteChanged();
            GetLangIdsCommand.RaiseCanExecuteChanged();
            GetStringCommand.RaiseCanExecuteChanged();
        }

        private async void LoadDescriptorsFromDeviceAsync(PnpDeviceInfo deviceInfo)
        {
            // Safe UI Update: Clear lists and update status on the UI thread
            // Use InvokeAsync to ensure this happens on the correct thread regardless of caller.
            _dispatcherService.Invoke(() =>
            {
                RootNodes.Clear();
                DescriptorFields.Clear();
                StatusMessage = "Loading descriptors...";
            });

            string parentId = deviceInfo.ParentInstanceId;
            uint busAddress = (uint)deviceInfo.BusAddress;

            try
            {
                // Perform I/O and build the object graph.
                // Return a tuple to carry both results back to the UI thread
                var (Set, Nodes) = await Task.Run(() =>
                {
                    var dSet = UsbDescriptorReader.GetDescriptorSet(parentId, busAddress);
                    var nodes = BuildDescriptorTree(dSet);
                    return (Set: dSet, Nodes: nodes);
                });

                // Safe UI Update: Update the ObservableRangeCollection on the UI thread
                _dispatcherService.Invoke(() =>
                {
                    _descriptorSet = Set;

                    // This raises CollectionChanged, which MUST happen on the UI thread
                    RootNodes.AddRange(Nodes);

                    StatusMessage = $"Loaded descriptors for {parentId} ({busAddress})";
                    RefreshCommands();
                });
            }
            catch (Exception ex)
            {
                // Safe UI Update: Error reporting
                _dispatcherService.Invoke(() =>
                {
                    StatusMessage = $"Failed to load descriptors: {ex.Message}";
                    _descriptorSet = null;
                    RefreshCommands();
                });
            }
        }

        // Helper tree building logic (safe for background thread)
        private List<DescriptorTreeNode> BuildDescriptorTree(UsbDescriptorSet set)
        {
            var configDescriptors = new List<DescriptorTreeNode>();

            foreach (var cfg in set.Configurations)
            {
                var configNode = new DescriptorTreeNode
                (
                    $"Configuration {cfg.ConfigurationDescriptor.ConfigurationValue}",
                    cfg.ConfigurationDescriptor,
                    new Dictionary<string, string>
                    {
                        ["Configuration Name"] = cfg.ConfigurationString
                    }
                );

                // Process Raw Descriptors
                foreach (var miscDescr in cfg.RawDescriptors)
                {
                    configNode.AddChild(new DescriptorTreeNode
                    (
                        Enum.IsDefined(typeof(UsbDescriptorType), miscDescr.DescriptorType) ?
                            $"{miscDescr.DescriptorType}" :
                            $"Unknown 0x{miscDescr.DescriptorType:x2}",
                        miscDescr
                    ));
                }

                // Process Interfaces
                foreach (var iface in cfg.Interfaces)
                {
                    var ifaceNode = new DescriptorTreeNode
                    (
                        $"Interface {iface.InterfaceDescriptor.InterfaceNumber}-{iface.InterfaceDescriptor.AlternateSetting}",
                        iface.InterfaceDescriptor,
                        new Dictionary<string, string>
                        {
                            ["Interface Name"] = iface.InterfaceString
                        }
                    );

                    // Process Endpoints
                    foreach (var epDescr in iface.EndpointDescriptors)
                    {
                        ifaceNode.AddChild(new DescriptorTreeNode
                        (
                            $"Endpoint {epDescr.TransferType} 0x{epDescr.EndpointAddress:x2}",
                            epDescr
                        ));
                    }

                    // Process Interface Raw Descriptors
                    foreach (var miscDescr in iface.RawDescriptors)
                    {
                        ifaceNode.AddChild(new DescriptorTreeNode
                        (
                            Enum.IsDefined(typeof(UsbDescriptorType), miscDescr.DescriptorType) ?
                                $"{miscDescr.DescriptorType}" :
                                $"Unknown 0x{miscDescr.DescriptorType:x2}",
                            miscDescr
                        ));
                    }

                    configNode.AddChild(ifaceNode);
                }
                configDescriptors.Add(configNode);
            }

            // Create the Root Device Node
            var rootNode = new DescriptorTreeNode
            (
                "Device Descriptor",
                set.DeviceDescriptor,
                new Dictionary<string, string>
                {
                    ["Manufacturer"] = set.ManufacturerString,
                    ["Product"] = set.ProductString,
                    ["Serial Number"] = set.SerialNumberString,
                },
                new ObservableRangeCollection<DescriptorTreeNode>(configDescriptors)
            );

            return new List<DescriptorTreeNode> { rootNode };
        }

        private void RefreshCommands()
        {
            SaveAsCommand.RaiseCanExecuteChanged();
            GetLangIdsCommand.RaiseCanExecuteChanged();
            GetStringCommand.RaiseCanExecuteChanged();
        }

        private void PopulateFieldsViewModel(DescriptorTreeNode instance)
        {
            if (instance == null)
            {
                DescriptorFields.Clear();
                return;
            }

            // Use ToString() to get a formatted string representation of the instance
            // and split it into lines for processing.
            {
                var rows = instance.Descriptor.ToString()
                .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries)
                .Select(line =>
                {
                    var parts = line.Split(new[] { ':' }, 2);
                    // Skip lines that don't have a colon
                    if (parts.Length < 2)
                        return null;
                    return new NamedValueViewModel(parts[0].Trim(), parts[1].Trim());
                })
                .Where(item => item != null); // Filter out any null items

                // Append any additional strings associated with the descriptor
                rows = rows.Concat(
                    instance.StringFields.Where(kv => kv.Value != null)
                    .Select(kv => new NamedValueViewModel(kv.Key, $"\"{kv.Value}\""))
                );

                DescriptorFields.ClearAndAddRange(rows);
            }
        }

        private void GetLangIds(object param)
        {
            if (_deviceInfo == null)
            {
                StatusMessage = "No device selected.";
                return;
            }
            try
            {
                var langIds = UsbDescriptorReader.GetSupportedLanguageIds(_deviceInfo.ParentInstanceId, (uint)_deviceInfo.BusAddress);
                var suffix = langIds.Count() == 1 ? "" : "s";
                StatusMessage = $"Found {langIds.Count()} language ID{suffix}: " +
                    $"{string.Join(", ", langIds.Select(id => $"0x{id:x4}"))}";
            }
            catch (Exception ex)
            {
                StatusMessage = ex.Message;
            }
        }

        private void GetString(object param)
        {
            if (_deviceInfo == null)
            {
                StatusMessage = "No device selected.";
                return;
            }
            try
            {
                byte idx = byte.Parse((string)param);
                // DeviceIoControl call returns "device is not functioning" for invalid indexes.
                var strDescriptor = UsbDescriptorReader.GetStringDescriptor(_deviceInfo.ParentInstanceId, (uint)_deviceInfo.BusAddress, idx);
                StatusMessage = $"String {idx}: \"{strDescriptor.String}\"";
            }
            catch (Exception ex)
            {
                StatusMessage = ex.Message;
            }
        }

        private void SaveAs(object param)
        {
            if (_descriptorSet == null)
                return;

            var result = _fileService.RequestSavePath(
                title: "Save Descriptors",
                defaultFileName: $"Descriptors_{DateTime.Now:yyyyMMdd_HHmmss}",
                filter: "Text File (*.txt)|*.txt");

            if (!result.IsConfirmed)
                return;

            try
            {
                _fileService.WriteAllText(result.FilePath, _descriptorSet.ToString());
                StatusMessage = $"Descriptors saved to {result.FilePath}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error saving file: {ex.Message}";
            }
        }
    }
}
