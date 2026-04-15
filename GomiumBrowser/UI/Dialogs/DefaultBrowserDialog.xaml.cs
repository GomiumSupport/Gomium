using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using GomiumBrowser.Settings;
using Microsoft.Win32;

namespace GomiumBrowser.UI.Dialogs
{
    public partial class DefaultBrowserDialog : Window
    {
        public DefaultBrowserDialog() { InitializeComponent(); }

        public static bool ShouldShow()
        {
            var cfg = SettingsManager.Instance.Settings;
            // Only ask once — when DefaultBrowserAsked is false (never shown before)
            if (cfg.DefaultBrowserAsked) return false;
            // Mark as asked so it won't show again unless user resets settings
            return true;
        }

        public static bool IsDefaultBrowser()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\http\UserChoice");
                var prog = key?.GetValue("ProgId") as string ?? "";
                return prog.Contains("GomiumBrowser", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private void SetDefault_Click(object s, RoutedEventArgs e)
        {
            MarkAsked();
            RegisterAndSetDefault();
            Close();
        }

        private void NotNow_Click(object s, RoutedEventArgs e)
        {
            if (DontAskCheck.IsChecked != true)
            {
                // Will ask again next launch
            }
            else
            {
                MarkAsked();
            }
            Close();
        }

        private void SavePrefs() => MarkAsked();

        private static void MarkAsked()
        {
            SettingsManager.Instance.Settings.DefaultBrowserAsked = true;
            SettingsManager.Instance.Save();
        }

        public static void RegisterAndSetDefault()
        {
            try
            {
                var exePath = Process.GetCurrentProcess().MainModule?.FileName
                    ?? Path.Combine(AppContext.BaseDirectory, "GomiumBrowser.exe");

                // Register ProgId
                SetReg($@"Software\Classes\GomiumBrowser\Application", "ApplicationName", "Gomium Browser");
                SetReg($@"Software\Classes\GomiumBrowser\DefaultIcon", "", $"{exePath},0");
                SetReg($@"Software\Classes\GomiumBrowser\shell\open\command", "", $"\"{exePath}\" \"%1\"");

                // Register capabilities
                SetReg(@"Software\GomiumBrowser\Capabilities", "ApplicationName", "Gomium Browser");
                SetReg(@"Software\GomiumBrowser\Capabilities", "ApplicationDescription", "Fast modern browser");
                SetReg(@"Software\GomiumBrowser\Capabilities\URLAssociations", "http", "GomiumBrowser");
                SetReg(@"Software\GomiumBrowser\Capabilities\URLAssociations", "https", "GomiumBrowser");
                SetReg(@"Software\GomiumBrowser\Capabilities\FileAssociations", ".html", "GomiumBrowser");
                SetReg(@"Software\GomiumBrowser\Capabilities\FileAssociations", ".htm", "GomiumBrowser");

                // Register in RegisteredApplications
                SetReg(@"Software\RegisteredApplications", "GomiumBrowser",
                    @"Software\GomiumBrowser\Capabilities");

                // Open Windows default apps settings
                Process.Start(new ProcessStartInfo(
                    "ms-settings:defaultapps") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not set as default: " + ex.Message,
                    "Gomium", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private static void SetReg(string keyPath, string name, string value)
        {
            using var key = Registry.CurrentUser.CreateSubKey(keyPath);
            key.SetValue(name, value);
        }
    }
}
