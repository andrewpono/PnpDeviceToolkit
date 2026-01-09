using System;
using System.Linq;


namespace Anp.PnpDeviceViewer.ViewModels
{
    public partial class MainViewModel
    {
        private void SaveAs(object param)
        {
            if (!DeviceList.Any())
            {
                StatusText = "There is no data to save.";
                return;
            }

            var result = _fileService.RequestSavePath(
                title: "Save Device List",
                defaultFileName: $"PnpEvents_{DateTime.Now:yyyyMMdd_HHmmss}",
                filter: "Text File (*.txt)|*.txt|CSV File (*.csv)|*.csv"
            );

            if (!result.IsConfirmed) return;

            try
            {
                bool isCsv = result.FilterIndex == 2;

                // Delegate generation to service
                string content = _exportService.GenerateExportContent(DeviceList, isCsv);

                _fileService.WriteAllText(result.FilePath, content);
                StatusText = $"Data saved to {result.FilePath}";
            }
            catch (Exception ex)
            {
                StatusText = $"Save failed: {ex.Message}";
            }
        }
    }
}
