using Microsoft.Win32;
using System.IO;


namespace Anp.PnpDeviceViewer.Services
{
    public class FileService : IFileService
    {
        public SaveFileResult RequestSavePath(string title, string defaultFileName, string filter)
        {
            var saveFileDialog = new SaveFileDialog
            {
                Title = title,
                FileName = defaultFileName,
                Filter = filter
            };

            bool? result = saveFileDialog.ShowDialog();

            return new SaveFileResult
            {
                IsConfirmed = result == true,
                FilePath = saveFileDialog.FileName,
                FilterIndex = saveFileDialog.FilterIndex
            };
        }

        public void WriteAllText(string filePath, string content)
        {
            // Simple wrapper for System.IO
            File.WriteAllText(filePath, content);
        }
    }
}
