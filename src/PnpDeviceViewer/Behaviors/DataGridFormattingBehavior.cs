using Microsoft.Xaml.Behaviors;
using System;
using System.Windows.Controls;
using System.Windows.Data;


namespace Anp.PnpDeviceViewer.Behaviors
{
    public class DataGridFormattingBehavior : Behavior<DataGrid>
    {
        // Configurable formats allow changing style without recompiling logic
        public string DateTimeFormat { get; set; } = "HH:mm:ss.fff";
        public string HexFormat { get; set; } = "0x{0:x4}";
        public string NullText { get; set; } = "";

        protected override void OnAttached()
        {
            base.OnAttached();
            AssociatedObject.AutoGeneratingColumn += OnAutoGeneratingColumn;
        }

        protected override void OnDetaching()
        {
            base.OnDetaching();
            AssociatedObject.AutoGeneratingColumn -= OnAutoGeneratingColumn;
        }

        private void OnAutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            // Handle Nullable<ushort> (and standard ushort if needed)
            if (e.PropertyType == typeof(ushort?) || e.PropertyType == typeof(ushort))
            {
                if (e.Column is DataGridTextColumn textColumn)
                {
                    textColumn.Binding.StringFormat = HexFormat;

                    // Specific handling for nulls in bound columns
                    if (textColumn.Binding is Binding binding)
                    {
                        binding.TargetNullValue = NullText;
                    }
                }
            }
            // Handle DateTime
            else if (e.PropertyType == typeof(DateTime) || e.PropertyType == typeof(DateTime?))
            {
                if (e.Column is DataGridTextColumn textColumn)
                {
                    textColumn.Binding.StringFormat = DateTimeFormat;
                }
            }
        }
    }
}
