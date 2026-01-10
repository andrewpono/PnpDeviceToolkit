namespace Anp.PnpDeviceViewer.Services
{
    public interface ISettingsService
    {
        /// <summary>
        /// Loads settings (returns defaults if missing/corrupt).
        /// </summary>
        /// <returns>The loaded settings.</returns>
        AppSettings Load();

        /// <summary>
        /// Saves settings (best-effort).
        /// </summary>
        void Save(AppSettings settings);

        /// <summary>
        /// Attempts to open the application's settings directory for access using the system file explorer.
        /// </summary>
        /// <returns><see langword="true"/> if the settings directory was successfully opened; otherwise, <see
        /// langword="false"/>.</returns>
        bool TryOpenSettingsDirectory();
    }
}

