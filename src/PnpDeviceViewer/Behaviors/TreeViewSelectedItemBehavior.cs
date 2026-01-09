using Microsoft.Xaml.Behaviors;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;


namespace Anp.PnpDeviceViewer.Behaviors
{

    // Behavior to enable binding to the SelectedItem of a TreeView
    // http://stackoverflow.com/a/18700099/4227
    // This class is a "hack" to bind TreeView.SelectedItem.
    // The method GetTreeViewItem and specifically FindVisualChild
    // forces the instantiation of visual containers (ApplyTemplate).
    // If the tree is large, this will defeat WPF UI Virtualization,
    // causing the UI to freeze while it generates visual objects
    // for every single node in the tree just to find the selected one.
    public class TreeViewSelectedItemBehavior : Behavior<TreeView>
    {
        #region SelectedItem Property

        public object SelectedItem
        {
            get { return GetValue(SelectedItemProperty); }
            set { SetValue(SelectedItemProperty, value); }
        }

        public static readonly DependencyProperty SelectedItemProperty =
            DependencyProperty.Register("SelectedItem", typeof(object), 
                typeof(TreeViewSelectedItemBehavior), 
                new UIPropertyMetadata(null, OnSelectedItemChanged));

        // http://stackoverflow.com/a/27447702/208817
        private static void OnSelectedItemChanged(DependencyObject sender, 
            DependencyPropertyChangedEventArgs e)
        {
            void selectTreeViewItem(TreeViewItem tvi2)
            {
                if (tvi2 != null)
                {
                    tvi2.IsSelected = true;
                    tvi2.Focus();
                }
            }

            var tvi = e.NewValue as TreeViewItem;

            if (tvi == null)
            {
                var tree = ((TreeViewSelectedItemBehavior)sender).AssociatedObject;
                if (!tree.IsLoaded)
                {
                    void handler(object sender2, RoutedEventArgs e2)
                    {
                        tvi = GetTreeViewItem(tree, e.NewValue);
                        selectTreeViewItem(tvi);
                        tree.Loaded -= handler;
                    }

                    tree.Loaded += handler;

                    return;
                }
                tvi = GetTreeViewItem(tree, e.NewValue);
            }

            selectTreeViewItem(tvi);
        }

        #endregion

        #region Private

        private void OnTreeViewSelectedItemChanged(object sender, 
            RoutedPropertyChangedEventArgs<object> e)
        {
            SelectedItem = e.NewValue;
        }

        private static TreeViewItem GetTreeViewItem(ItemsControl container, object item, int maxDepth = 128)
        {
            if (maxDepth <= 0)
            {
                Debug.WriteLine("TreeView search exceeded maximum depth");
                return null;
            }

            if (container != null)
            {
                if (container.DataContext == item)
                {
                    return container as TreeViewItem;
                }

                // Expand the current container
                if (container is TreeViewItem currentTreeViewItem && !currentTreeViewItem.IsExpanded)
                {
                    container.SetValue(TreeViewItem.IsExpandedProperty, true);
                }

                // Try to generate the ItemsPresenter and the ItemsPanel.
                // by calling ApplyTemplate.  Note that in the 
                // virtualizing case even if the item is marked 
                // expanded we still need to do this step in order to 
                // regenerate the visuals because they may have been virtualized away.

                container.ApplyTemplate();
                var itemsPresenter =
                    (ItemsPresenter)container.Template.FindName("ItemsHost", container);
                if (itemsPresenter != null)
                {
                    itemsPresenter.ApplyTemplate();
                }
                else
                {
                    // The Tree template has not named the ItemsPresenter, 
                    // so walk the descendents and find the child.
                    if (VisualTreeHelper.GetChildrenCount(container) == 0)
                    {
                        return null;
                    }
                    itemsPresenter = FindVisualChild<ItemsPresenter>(container);
                    if (itemsPresenter == null)
                    {
                        container.UpdateLayout();
                        itemsPresenter = FindVisualChild<ItemsPresenter>(container);
                    }
                }

                var itemsHostPanel = (Panel)VisualTreeHelper.GetChild(itemsPresenter, 0);

                // Ensure that the generator for this panel has been created.
                _ = itemsHostPanel.Children;
                for (int i = 0, count = container.Items.Count; i < count; i++)
                {
                    var subContainer = (TreeViewItem)container.ItemContainerGenerator.ContainerFromIndex(i);
                    if (subContainer == null)
                    {
                        continue;
                    }

                    subContainer.BringIntoView();

                    // Search the next level for the object. Limited depth recursion just in case.
                    var resultContainer = GetTreeViewItem(subContainer, item, maxDepth - 1);
                    if (resultContainer != null)
                    {
                        return resultContainer;
                    }
                    else
                    {
                        // The object is not under this TreeViewItem
                        // so collapse it.
                        //subContainer.IsExpanded = false;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Search for an element of a certain type in the visual tree.
        /// </summary>
        /// <typeparam name="T">The type of element to find.</typeparam>
        /// <param name="visual">The parent element.</param>
        /// <returns></returns>
        private static T FindVisualChild<T>(Visual visual) where T : Visual
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(visual); i++)
            {
                Visual child = (Visual)VisualTreeHelper.GetChild(visual, i);
                if (child != null)
                {
                    if (child is T correctlyTyped)
                    {
                        return correctlyTyped;
                    }

                    T descendent = FindVisualChild<T>(child);
                    if (descendent != null)
                    {
                        return descendent;
                    }
                }
            }

            return null;
        }

        #endregion

        #region Protected

        protected override void OnAttached()
        {
            base.OnAttached();

            AssociatedObject.SelectedItemChanged += OnTreeViewSelectedItemChanged;
        }

        protected override void OnDetaching()
        {
            base.OnDetaching();

            if (AssociatedObject != null)
            {
                AssociatedObject.SelectedItemChanged -= OnTreeViewSelectedItemChanged;
            }
        }

        #endregion
    }
}
