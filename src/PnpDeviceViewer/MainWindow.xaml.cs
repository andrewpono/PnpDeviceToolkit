using System.Windows;


namespace Anp.PnpDeviceViewer
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

            // Using the name of type as key (but don't crash if WindowPlace is unavailable)
            var app = Application.Current as App;
            app?.WindowPlace?.Register(this);
        }
    }
}
