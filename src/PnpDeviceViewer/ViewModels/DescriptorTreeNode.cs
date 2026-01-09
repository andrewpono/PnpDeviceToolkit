using MvvmHelpers;
using System;
using System.Collections.Generic;


namespace Anp.PnpDeviceViewer.ViewModels
{
    /// <summary>
    /// Represents a node in the descriptor hierarchy.
    /// </summary>
    public class DescriptorTreeNode
    {
        public DescriptorTreeNode(string name, object descriptor)
            : this(name, descriptor, null, null)
        {
        }

        public DescriptorTreeNode(string name, object descriptor, Dictionary<string, string> stringFields)
            : this(name, descriptor, stringFields, null)
        {
        }

        public DescriptorTreeNode(string name, object descriptor, Dictionary<string, string> stringFields, 
            ObservableRangeCollection<DescriptorTreeNode> children)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Descriptor = descriptor ?? throw new ArgumentNullException(nameof(descriptor));
            if (stringFields != null)
            {
                StringFields = stringFields;
            }
            if (children != null)
            {
                Children = children;
            }
        }

        public string Name { get; }

        public object Descriptor { get; }

        public Dictionary<string, string> StringFields { get; } = new Dictionary<string, string>();

        public ObservableRangeCollection<DescriptorTreeNode> Children { get; } 
            = new ObservableRangeCollection<DescriptorTreeNode>();

        public void AddChild(DescriptorTreeNode child)
        {
            if (child == null) 
                throw new ArgumentNullException(nameof(child));
            Children.Add(child);
        }
    }
}
