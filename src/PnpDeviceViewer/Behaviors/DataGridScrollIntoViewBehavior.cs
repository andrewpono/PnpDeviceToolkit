using Microsoft.Xaml.Behaviors;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;


namespace Anp.PnpDeviceViewer.Behaviors
{
    /// <summary>
    /// Scrolls the DataGrid's selected item into view whenever <see cref="ScrollTrigger"/> changes.
    /// Bind <see cref="ScrollTrigger"/> one-way to the same source property that drives the DataGrid's
    /// <c>SelectedItem</c> (e.g. <c>SelectedDevice</c>). The behavior fires on every value change,
    /// leaving user-initiated scrolling completely unaffected.
    /// </summary>
    public sealed class DataGridScrollIntoViewBehavior : Behavior<DataGrid>
    {
        /// <summary>
        /// Bind one-way to the ViewModel property that is set programmatically when a new item
        /// should be scrolled into view (e.g. <c>SelectedDevice</c>).
        /// </summary>
        public static readonly DependencyProperty ScrollTriggerProperty =
            DependencyProperty.Register(
                nameof(ScrollTrigger),
                typeof(object),
                typeof(DataGridScrollIntoViewBehavior),
                new PropertyMetadata(null, OnScrollTriggerChanged));

        public object ScrollTrigger
        {
            get => GetValue(ScrollTriggerProperty);
            set => SetValue(ScrollTriggerProperty, value);
        }

        private static void OnScrollTriggerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((DataGridScrollIntoViewBehavior)d).ScrollToCurrentSelection();
        }

        protected override void OnAttached()
        {
            base.OnAttached();
            AssociatedObject.Loaded += OnLoaded;
        }

        protected override void OnDetaching()
        {
            if (AssociatedObject != null)
                AssociatedObject.Loaded -= OnLoaded;

            base.OnDetaching();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // Fires on first render and whenever the grid is re-shown after being hidden.
            // Scrolling into view each time is intentional: ensures the selected item is visible
            // whenever the grid becomes visible, including on initial load with a restored selection.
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

            // Delay so layout/virtualization can generate the row container if needed.
            grid.Dispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new Action(() =>
                {
                    var current = grid.SelectedItem;
                    if (current == null)
                        return;

                    if (!grid.Items.Contains(current))
                        return;

                    grid.ScrollIntoView(current);
                }));
        }
    }
}
