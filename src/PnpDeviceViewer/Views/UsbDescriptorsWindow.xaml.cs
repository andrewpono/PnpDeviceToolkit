using System;
using System.Windows;


namespace Anp.PnpDeviceViewer.Views
{
    /// <summary>
    /// Interaction logic for UsbDescriptorsWindow.xaml
    /// </summary>
    public partial class UsbDescriptorsWindow : Window
    {
        public UsbDescriptorsWindow()
        {
            InitializeComponent();
        }

        protected override void OnClosed(EventArgs e)
        {
            (DataContext as IDisposable)?.Dispose();
            base.OnClosed(e);
        }
    }
}
