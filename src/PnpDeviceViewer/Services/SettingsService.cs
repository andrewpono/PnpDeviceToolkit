using System;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Xml.Serialization;

namespace Anp.PnpDeviceViewer.Services
{
    public sealed class SettingsService : ISettingsService
    {
        private const string SettingsFileName = "AppSettings.xml";
        private readonly string settingsFilePath;
        private readonly string settingsDirectoryPath;

        // Cache a single serializer instance for the whole process.
        // There will be an Exception thrown here: System.IO.FileNotFoundException in mscorlib.dll”
        // on an app startup. It's a first‑chance exception that XmlSerializer throws and catches
        // internally while it probes for a pre-generated serializer assembly.
        // If it can’t find that DLL, it throws FileNotFoundException, catches it,
        // and then falls back to runtime serializer generation. Visible in output window, harmless.
        private static readonly Lazy<XmlSerializer> AppSettingsSerializer =
            new Lazy<XmlSerializer>(() => new XmlSerializer(typeof(AppSettings)), isThreadSafe: true);

        private static XmlSerializer Serializer => AppSettingsSerializer.Value;

        public SettingsService()
        {
            settingsDirectoryPath = GetDefaultSettingsPath() ?? AppDomain.CurrentDomain.BaseDirectory;
            settingsFilePath = Path.Combine(settingsDirectoryPath, SettingsFileName);
        }

        public static string GetDefaultSettingsPath()
        {
            try
            {
                var userConfig = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal);
                var settingsDir = Path.GetDirectoryName(userConfig.FilePath);

                if (settingsDir != null && !Directory.Exists(settingsDir))
                    Directory.CreateDirectory(settingsDir);

                return settingsDir;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to resolve settings path via ConfigurationManager: {ex}");
                return null;
            }
        }

        public AppSettings Load()
        {
            if (string.IsNullOrEmpty(settingsFilePath) || !File.Exists(settingsFilePath))
                return new AppSettings();

            try
            {
                using (var fs = new FileStream(settingsFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    return (AppSettings)Serializer.Deserialize(fs) ?? new AppSettings();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error loading settings: {ex}");
                return new AppSettings();
            }
        }

        public void Save(AppSettings settings)
        {
            if (string.IsNullOrEmpty(settingsFilePath))
                return;
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            try
            {
                if (!string.IsNullOrEmpty(settingsDirectoryPath) && !Directory.Exists(settingsDirectoryPath))
                    Directory.CreateDirectory(settingsDirectoryPath);

                using (var fs = new FileStream(settingsFilePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    Serializer.Serialize(fs, settings);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error saving settings: {ex}");
            }
        }

        public bool TryOpenSettingsDirectory()
        {
            try
            {
                if (Directory.Exists(settingsDirectoryPath))
                {
                    Process.Start(settingsDirectoryPath);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error opening settings directory: {ex}");
                return false;
            }
        }
    }
}
