using System;


namespace Anp.PnpDeviceViewer.Services
{
    public interface IDispatcherService
    {
        /// <summary>
        /// Executes the specified action on the UI thread.
        /// </summary>
        void Invoke(Action action);
    }
}
