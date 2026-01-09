

namespace Anp.PnpDeviceViewer.Services
{
    public struct SaveFileResult
    {
        public bool IsConfirmed;
        public string FilePath;
        public int FilterIndex;
    }

    public interface IFileService
    {
        /// <summary>
        /// Opens a Save File Dialog and returns the user's choice.
        /// </summary>
        SaveFileResult RequestSavePath(string title, string defaultFileName, string filter);

        /// <summary>
        /// Writes text content to the specified file path.
        /// </summary>
        void WriteAllText(string filePath, string content);
    }
}
