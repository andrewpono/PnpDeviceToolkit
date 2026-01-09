

namespace Anp.PnpDeviceViewer.Services
{
    public interface IWindowManager
    {
        /// <summary>
        /// Shows a non-modal window for the given ViewModel.
        /// </summary>
        void ShowWindow(object viewModel);

        /// <summary>
        /// Shows a modal dialog for the given ViewModel.
        /// </summary>
        bool? ShowDialog(object viewModel);

        /// <summary>
        /// Shows a modal OK/Cancel dialog with provided text.
        /// </summary>
        bool ShowConfirmationDialog(string message, string caption);
    }
}
