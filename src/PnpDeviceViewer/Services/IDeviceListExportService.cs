using Anp.PnpDeviceViewer.ViewModels;
using System.Collections.Generic;


namespace Anp.PnpDeviceViewer.Services
{
    public interface IDeviceListExportService
    {
        string GenerateExportContent(IEnumerable<DeviceInfoRecord> devices, bool isCsv);
    }
}
