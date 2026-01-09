using System.Linq;


namespace Anp.PnpDeviceViewer.ViewModels
{
    public partial class MainViewModel
    {
        private void SelectTreeNode(DeviceInfoRecord info)
        {
            if (_isSelectionSyncInProgress || !_isDeviceTreeEnabled)
                return;

            _isSelectionSyncInProgress = true;

            try
            {
                if (info == null || DeviceTreeRoots == null || !DeviceTreeRoots.Any())
                {
                    SelectedTreeNode = null;
                    return;
                }

                var instanceId = info.DeviceInfo?.InstanceId;
                if (string.IsNullOrWhiteSpace(instanceId))
                {
                    SelectedTreeNode = null;
                    return;
                }

                DeviceTreeNode node = null;

                // Fast path: dictionary lookup
                _deviceTreeIndex?.TryGetValue(instanceId, out node);

                SelectedTreeNode = node;
            }
            finally
            {
                _isSelectionSyncInProgress = false;
            }
        }

        private void SelectDeviceFromTreeNode(DeviceTreeNode node)
        {
            if (_isSelectionSyncInProgress)
                return;

            _isSelectionSyncInProgress = true;
            try
            {
                // Clicking blank/dummy nodes (or clearing selection) should clear list selection
                var instanceId = node?.InfoRecord?.DeviceInfo?.InstanceId;
                if (string.IsNullOrWhiteSpace(instanceId))
                {
                    SelectedDevice = null;
                    return;
                }

                // If list is already on the same device (even if a different duplicate row),
                // keep it to avoid "jumping" between duplicates.
                if (SelectedDevice != null && InstanceIdComparer.Equals(SelectedDevice.DeviceInfo.InstanceId, instanceId))
                    return;

                // Prefer an item that actually exists in DeviceList (DataGrid selection needs the same reference)
                var match = DeviceList?.FirstOrDefault(d => InstanceIdComparer.Equals(d.DeviceInfo.InstanceId, instanceId));

                SelectedDevice = match ?? node.InfoRecord; // node.InfoRecord should usually be present in DeviceList
            }
            finally
            {
                _isSelectionSyncInProgress = false;
            }
        }
    }
}
