using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Anp.PnpDeviceViewer.Behaviors
{
    /// <summary>
    /// Switches a TabControl to auto-hide its tab headers when there is only one or zero visible tabs.
    /// Automatically selects the last visible tab in that case. On startup, selects the first visible tab.
    /// </summary>
    public static class TabControlAutoHideHeaderBehavior
    {
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(TabControlAutoHideHeaderBehavior),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static void SetIsEnabled(DependencyObject element, bool value)
            => element.SetValue(IsEnabledProperty, value);

        public static bool GetIsEnabled(DependencyObject element)
            => (bool)element.GetValue(IsEnabledProperty);

        private static readonly DependencyProperty WatcherProperty =
            DependencyProperty.RegisterAttached(
                "Watcher",
                typeof(Watcher),
                typeof(TabControlAutoHideHeaderBehavior),
                new PropertyMetadata(null));

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (!(d is TabControl tabControl)) 
                return;

            if ((bool)e.NewValue)
            {
                if (tabControl.GetValue(WatcherProperty) is Watcher) 
                    return;

                var watcher = new Watcher(tabControl);
                tabControl.SetValue(WatcherProperty, watcher);
            }
            else
            {
                if (tabControl.GetValue(WatcherProperty) is Watcher watcher)
                {
                    watcher.Dispose();
                    tabControl.ClearValue(WatcherProperty);
                }
            }
        }

        private sealed class Watcher : IDisposable
        {
            private static readonly DependencyPropertyDescriptor VisibilityDescriptor =
                DependencyPropertyDescriptor.FromProperty(UIElement.VisibilityProperty, typeof(UIElement));

            private readonly TabControl _tabControl;
            private readonly List<TabItem> _hookedTabItems = new List<TabItem>();

            private Panel _headerHostPanel;
            private bool _disposed;
            private bool _suppressSelectionChanged;

            public Watcher(TabControl tabControl)
            {
                _tabControl = tabControl ?? throw new ArgumentNullException(nameof(tabControl));

                _tabControl.Loaded += OnLoaded;
                _tabControl.Unloaded += OnUnloaded;

                _tabControl.ItemContainerGenerator.StatusChanged += OnGeneratorStatusChanged;
                _tabControl.ItemContainerGenerator.ItemsChanged += OnItemsChanged;

                _tabControl.SelectionChanged += OnSelectionChanged;

                if (_tabControl.IsLoaded)
                    Update();
            }

            public void Dispose()
            {
                if (_disposed) 
                    return;
                _disposed = true;

                UnhookTabItems();

                _tabControl.Loaded -= OnLoaded;
                _tabControl.Unloaded -= OnUnloaded;

                _tabControl.ItemContainerGenerator.StatusChanged -= OnGeneratorStatusChanged;
                _tabControl.ItemContainerGenerator.ItemsChanged -= OnItemsChanged;

                _tabControl.SelectionChanged -= OnSelectionChanged;

                // Best-effort restore
                EnsureHeaderHostPanel();
                if (_headerHostPanel != null)
                    _headerHostPanel.Visibility = Visibility.Visible;
            }

            private void OnLoaded(object sender, RoutedEventArgs e) => Update();

            private void OnUnloaded(object sender, RoutedEventArgs e)
            {
                // Avoid leaks if removed from visual tree
                UnhookTabItems();
            }

            private void OnGeneratorStatusChanged(object sender, EventArgs e) => Update();

            private void OnItemsChanged(object sender, ItemsChangedEventArgs e) => Update();

            private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
            {
                if (_suppressSelectionChanged) 
                    return;
                Update();
            }

            private void OnTabItemVisibilityChanged(object sender, EventArgs e) => Update();

            private void Update()
            {
                if (_disposed) 
                    return;

                // If items are data-bound, containers might not exist yet.
                // We'll update again when StatusChanged fires.
                if (_tabControl.Items.Count > 0 &&
                    _tabControl.ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated &&
                    !AllItemsAreTabItems())
                {
                    return;
                }

                HookTabItems();

                int visibleCount = 0;
                int firstVisibleIndex = -1;
                int lastVisibleIndex = -1;

                for (int i = 0; i < _tabControl.Items.Count; i++)
                {
                    if (TryGetTabItemAtIndex(i, out var ti) && ti.Visibility == Visibility.Visible)
                    {
                        visibleCount++;
                        if (firstVisibleIndex < 0) 
                            firstVisibleIndex = i;
                        lastVisibleIndex = i;
                    }
                }

                bool showHeaders = visibleCount > 1;

                EnsureHeaderHostPanel();
                if (_headerHostPanel != null)
                    _headerHostPanel.Visibility = showHeaders ? Visibility.Visible : Visibility.Collapsed;

                // Selection rules:
                // 1) If no selection yet (startup commonly): select tab 0 when headers are shown.
                //    If tab 0 isn't visible, fall back to first visible.
                // 2) If headers hidden (<=1 visible): select last visible tab.
                // 3) If current selected tab becomes invisible: select last visible tab.
                int desiredIndex;

                if (lastVisibleIndex < 0)
                {
                    // No visible tabs -> clear selection
                    desiredIndex = -1;
                }
                else if (_tabControl.SelectedIndex < 0)
                {
                    // Startup / no selection yet
                    if (showHeaders)
                    {
                        desiredIndex = IsTabVisibleAtIndex(0) ? 0 : firstVisibleIndex;
                    }
                    else
                    {
                        desiredIndex = lastVisibleIndex; // when headers hidden, force last visible
                    }
                }
                else
                {
                    bool selectedIsVisible = IsSelectedTabVisible();

                    if (!showHeaders)
                    {
                        // Headers hidden => force last visible
                        desiredIndex = lastVisibleIndex;
                    }
                    else if (!selectedIsVisible)
                    {
                        // Selection invalid => force last visible
                        desiredIndex = lastVisibleIndex;
                    }
                    else
                    {
                        // Keep current selection
                        desiredIndex = _tabControl.SelectedIndex;
                    }
                }

                if (_tabControl.SelectedIndex != desiredIndex)
                {
                    _suppressSelectionChanged = true;
                    try { _tabControl.SelectedIndex = desiredIndex; }
                    finally { _suppressSelectionChanged = false; }
                }
            }

            private bool IsTabVisibleAtIndex(int index)
            {
                return TryGetTabItemAtIndex(index, out var ti) && ti.Visibility == Visibility.Visible;
            }

            private bool AllItemsAreTabItems()
            {
                foreach (var item in _tabControl.Items)
                    if (!(item is TabItem))
                        return false;
                return true;
            }

            private bool IsSelectedTabVisible()
            {
                int i = _tabControl.SelectedIndex;
                if (i < 0 || i >= _tabControl.Items.Count) return false;

                return TryGetTabItemAtIndex(i, out var ti) && ti.Visibility == Visibility.Visible;
            }

            private bool TryGetTabItemAtIndex(int index, out TabItem tabItem)
            {
                tabItem = null;
                if (index < 0 || index >= _tabControl.Items.Count)
                    return false;

                var item = _tabControl.Items[index];

                tabItem = item as TabItem
                          ?? _tabControl.ItemContainerGenerator.ContainerFromItem(item) as TabItem;

                return tabItem != null;
            }

            private void HookTabItems()
            {
                UnhookTabItems();

                for (int i = 0; i < _tabControl.Items.Count; i++)
                {
                    if (!TryGetTabItemAtIndex(i, out var ti))
                        continue;

                    _hookedTabItems.Add(ti);
                    VisibilityDescriptor.AddValueChanged(ti, OnTabItemVisibilityChanged);
                }
            }

            private void UnhookTabItems()
            {
                for (int i = 0; i < _hookedTabItems.Count; i++)
                {
                    VisibilityDescriptor.RemoveValueChanged(_hookedTabItems[i], OnTabItemVisibilityChanged);
                }
                _hookedTabItems.Clear();
            }

            private void EnsureHeaderHostPanel()
            {
                if (_headerHostPanel != null && IsStillInVisualTree(_headerHostPanel))
                    return;

                _tabControl.ApplyTemplate();

                // First try: default template part name
                _headerHostPanel = _tabControl.Template?.FindName("HeaderPanel", _tabControl) as System.Windows.Controls.Panel;
                if (_headerHostPanel != null) 
                    return;

                // Fallback: find a TabPanel whose ItemsOwner is THIS TabControl
                foreach (var tabPanel in FindVisualChildren<TabPanel>(_tabControl))
                {
                    var owner = ItemsControl.GetItemsOwner(tabPanel);
                    if (ReferenceEquals(owner, _tabControl))
                    {
                        _headerHostPanel = tabPanel;
                        return;
                    }
                }
            }

            private static bool IsStillInVisualTree(DependencyObject obj)
            {
                if (obj is Visual v)
                    return PresentationSource.FromVisual(v) != null;

                return false;
            }

            private static IEnumerable<T> FindVisualChildren<T>(DependencyObject root) where T : DependencyObject
            {
                if (root == null) 
                    yield break;

                int count = VisualTreeHelper.GetChildrenCount(root);
                for (int i = 0; i < count; i++)
                {
                    var child = VisualTreeHelper.GetChild(root, i);

                    if (child is T typed)
                        yield return typed;

                    foreach (var nested in FindVisualChildren<T>(child))
                        yield return nested;
                }
            }
        }
    }
}
