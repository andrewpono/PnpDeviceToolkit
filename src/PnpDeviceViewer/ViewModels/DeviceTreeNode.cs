using System;
using System.Collections.ObjectModel;

namespace Anp.PnpDeviceViewer.ViewModels
{
    public sealed class DeviceTreeNode
    {
        // "Real device" node
        public DeviceTreeNode(DeviceInfoRecord infoRecord)
        {
            InfoRecord = infoRecord ?? throw new ArgumentNullException(nameof(infoRecord));

            InstanceId = infoRecord.DeviceInfo?.InstanceId;
            ParentInstanceId = infoRecord.DeviceInfo?.ParentInstanceId;

            Children = new ObservableCollection<DeviceTreeNode>();

            // Keep old naming behavior but null-safe
            Name = string.IsNullOrEmpty(infoRecord.DeviceInfo?.FriendlyName)
                ? (infoRecord.DeviceInfo?.Description ?? InstanceId ?? "<unknown>")
                : infoRecord.DeviceInfo.FriendlyName;
        }

        // Placeholder/missing-parent node (No DeviceInfoRecord available)
        private DeviceTreeNode(string instanceId, string name)
        {
            InstanceId = instanceId; // may be null/empty if caller passes nonsense; builder shouldn’t
            ParentInstanceId = null;
            Name = name ?? instanceId ?? "<unknown>";

            Children = new ObservableCollection<DeviceTreeNode>();
        }

        public static DeviceTreeNode CreateMissingParent(string parentInstanceId, string displayName)
        {
            return new DeviceTreeNode(parentInstanceId, displayName);
        }

        /// <summary>The original device record; null for placeholder nodes.</summary>
        public DeviceInfoRecord InfoRecord { get; }

        /// <summary>Tree key (works for both real + placeholder nodes).</summary>
        public string InstanceId { get; }

        /// <summary>Parent key (null for placeholders, or if unknown).</summary>
        public string ParentInstanceId { get; }

        /// <summary>Text shown in the TreeView.</summary>
        public string Name { get; set; }

        public ObservableCollection<DeviceTreeNode> Children { get; }
    }
}
