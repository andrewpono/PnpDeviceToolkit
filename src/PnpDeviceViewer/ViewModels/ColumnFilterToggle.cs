
namespace Anp.PnpDeviceViewer.ViewModels
{
    public class ColumnFilterToggle : MvvmHelpers.ObservableObject
    {
        private string columnName;
        public string ColumnName
        {
            get => columnName;
            set => SetProperty(ref columnName, value);
        }

        private bool isVisible = true; // default: true => no filter effect until user checks
        public bool IsVisible
        {
            get => isVisible;
            set => SetProperty(ref isVisible, value);
        }
    }
}
