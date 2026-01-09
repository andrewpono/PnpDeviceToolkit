using Microsoft.Xaml.Behaviors;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Anp.PnpDeviceViewer.Behaviors
{
    /// <summary>
    /// Keeps the currently selected item visible by scrolling it into view.
    /// Useful when selection is changed programmatically via binding (e.g. Tree -> List sync).
    /// </summary>
    public sealed class DataGridScrollIntoViewBehavior : Behavior<DataGrid>
    {
        protected override void OnAttached()
        {
            base.OnAttached();

            if (AssociatedObject == null)
                return;

            AssociatedObject.Loaded += OnLoaded;
            AssociatedObject.SelectionChanged += OnSelectionChanged;
        }

        protected override void OnDetaching()
        {
            if (AssociatedObject != null)
            {
                AssociatedObject.Loaded -= OnLoaded;
                AssociatedObject.SelectionChanged -= OnSelectionChanged;
            }

            base.OnDetaching();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ScrollToCurrentSelection();
        }

        private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ScrollToCurrentSelection();
        }

        private void ScrollToCurrentSelection()
        {
            var grid = AssociatedObject;
            if (grid == null)
                return;

            var item = grid.SelectedItem;
            if (item == null)
                return;

            // Guard: selection might temporarily point to an object not in Items (e.g. after a refresh).
            if (!grid.Items.Contains(item))
                return;

            // Delay so layout/virtualization can generate the row container if needed.
            grid.Dispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new Action(() =>
                {
                    var current = grid.SelectedItem;
                    if (current == null)
                        return;

                    // (Optional) re-check after the dispatcher hop
                    if (!grid.Items.Contains(current))
                        return;

                    grid.ScrollIntoView(current);
                }));
        }
    }
}
