using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;


namespace Anp.PnpDeviceViewer.ViewModels
{
    /// <summary>Builds a hierarchy from a flat collection of DeviceInfoRecord objects.</summary>
    internal class DeviceTreeBuilder
    {
        private static readonly StringComparer IdComparer = StringComparer.OrdinalIgnoreCase;

        /// <summary>
        /// Builds tree roots and returns an index of every node by InstanceId.
        /// </summary>
        /// <param name="flat">Collection of device records to build tree from.</param>
        /// <param name="index">Output read-only dictionary mapping InstanceId to DeviceTreeNode.
        /// Always non-null, but may be empty if input is null/empty.</param>
        /// <returns>Observable collection of root nodes. Never null.</returns>
        public static ObservableCollection<DeviceTreeNode> Build(
            IEnumerable<DeviceInfoRecord> flat,
            out IReadOnlyDictionary<string, DeviceTreeNode> index)
        {
            if (flat == null) 
                throw new ArgumentNullException(nameof(flat));

            // Always return a non-null dictionary.
            index = new Dictionary<string, DeviceTreeNode>(IdComparer);

            // Filter nulls defensively.
            var flatList = flat.Where(x => x != null).ToList();
            if (flatList.Count == 0)
                return new ObservableCollection<DeviceTreeNode>();

            // Group by InstanceId (one node per unique InstanceId).
            var groups = flatList
                .Where(p => p.DeviceInfo != null && !string.IsNullOrWhiteSpace(p.DeviceInfo.InstanceId))
                .GroupBy(p => p.DeviceInfo.InstanceId, IdComparer)
                .ToList();

            if (groups.Count == 0)
                return new ObservableCollection<DeviceTreeNode>();

            // Pick one "representative" record per InstanceId.
            // Prefer an entry that has ParentInstanceId to improve parent linking.
            var representativeById = groups.ToDictionary(
                g => g.Key,
                g => g.FirstOrDefault(x => x.DeviceInfo != null && !string.IsNullOrWhiteSpace(x.DeviceInfo.ParentInstanceId))
                     ?? g.First(),
                IdComparer);

            // Create ONE node per InstanceId.
            var lookup = representativeById.ToDictionary(
                kvp => kvp.Key,
                kvp => new DeviceTreeNode(kvp.Value),
                IdComparer);

            // Link each unique node ONCE.
            foreach (var kvp in representativeById)
            {
                string childId = kvp.Key;
                DeviceInfoRecord info = kvp.Value;

                string parentId = info.DeviceInfo?.ParentInstanceId;
                if (string.IsNullOrWhiteSpace(parentId))
                    continue;

                // Prevent self-parent cycles.
                if (IdComparer.Equals(childId, parentId))
                    continue;

                DeviceTreeNode childNode = lookup[childId];

                // Ensure parent exists (create placeholder if missing).
                if (!lookup.TryGetValue(parentId, out DeviceTreeNode parentNode))
                {
                    string displayName =
                        (info.DeviceInfo == null || string.IsNullOrWhiteSpace(info.DeviceInfo.ParentDisplayName))
                            ? parentId
                            : info.DeviceInfo.ParentDisplayName;

                    parentNode = DeviceTreeNode.CreateMissingParent(parentId, displayName);
                    lookup[parentId] = parentNode;
                }

                // Avoid duplicate linking.
                if (!parentNode.Children.Contains(childNode))
                    parentNode.Children.Add(childNode);
            }

            // Root detection should not rely on InfoRecord.DeviceInfo for placeholder nodes.
            var roots = lookup.Values
                .Where(n => string.IsNullOrWhiteSpace(n.ParentInstanceId) || !lookup.ContainsKey(n.ParentInstanceId))
                .OrderBy(n => n.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            // Expose the full node index.
            index = lookup;

            return new ObservableCollection<DeviceTreeNode>(roots);
        }
    }
}
