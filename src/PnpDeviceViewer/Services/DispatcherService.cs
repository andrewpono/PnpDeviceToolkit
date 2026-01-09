using System;
using System.Windows;


namespace Anp.PnpDeviceViewer.Services
{
    public class DispatcherService : IDispatcherService
    {
        public void Invoke(Action action)
        {
            // If we are already on the UI thread, execute immediately
            if (Application.Current.Dispatcher.CheckAccess())
            {
                action();
            }
            else
            {
                Application.Current.Dispatcher.Invoke(action);
            }
        }
    }
}
