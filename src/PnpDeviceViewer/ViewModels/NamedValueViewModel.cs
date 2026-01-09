
namespace Anp.PnpDeviceViewer.ViewModels
{
    /// <summary>
    /// Represents a named value pair for display in the UI.
    /// </summary>
    public class NamedValueViewModel
    {
        public string Name { get; }
        public object Value { get; }

        public NamedValueViewModel(string name, object value)
        {
            Name = name;
            Value = value;
        }
    }
}
