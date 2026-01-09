using MvvmHelpers;


namespace Anp.PnpDeviceViewer.ViewModels
{
    public class TextDisplayViewModel : BaseViewModel
    {
        public string TextContent { get; }

        public TextDisplayViewModel(string title, string textContent)
        {
            Title = title;
            TextContent = textContent;
        }
    }
}
