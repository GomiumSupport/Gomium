using System;
using System.IO;
using GomiumBrowser.Models;
using GomiumBrowser.Utilities;

namespace GomiumBrowser.Settings
{
    /// <summary>
    /// Loads and saves user settings as JSON. Singleton access pattern.
    /// </summary>
    public class SettingsManager
    {
        private static SettingsManager? _instance;
        public static SettingsManager Instance => _instance ??= new SettingsManager();

        public BrowserSettings Settings { get; private set; }

        private SettingsManager()
        {
            try
            {
                Settings = JsonStorage.LoadObject<BrowserSettings>(AppPaths.SettingsFile)
                           ?? new BrowserSettings();
            }
            catch
            {
                // If settings file is corrupt, start fresh
                Settings = new BrowserSettings();
                try { System.IO.File.Delete(AppPaths.SettingsFile); } catch { }
            }

            if (string.IsNullOrEmpty(Settings.DownloadFolder))
                Settings.DownloadFolder = AppPaths.DefaultDownloadFolder;
            
            // Ensure required fields have defaults
            if (string.IsNullOrEmpty(Settings.HomePage))
                Settings.HomePage = "https://www.google.com";
            if (string.IsNullOrEmpty(Settings.DefaultSearchEngine))
                Settings.DefaultSearchEngine = "Google";
            if (string.IsNullOrEmpty(Settings.SearchEngineUrl))
                Settings.SearchEngineUrl = "https://www.google.com/search?q=";
            if (string.IsNullOrEmpty(Settings.AccentColor))
                Settings.AccentColor = "#FF1A73E8";
        }

        public void Save() => JsonStorage.SaveObject(AppPaths.SettingsFile, Settings);
    }
}
