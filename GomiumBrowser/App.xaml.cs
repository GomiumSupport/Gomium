using System;
using System.Windows;
using System.Windows.Threading;

namespace GomiumBrowser
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            DispatcherUnhandledException += (s, ex) =>
            {
                ex.Handled = true;
                System.Diagnostics.Debug.WriteLine(
                    "[Unhandled] " + ex.Exception.GetType().Name + ": " + ex.Exception.Message);
            };

            base.OnStartup(e);
            GomiumBrowser.Utilities.AppPaths.EnsureDirectoriesExist();
            GomiumBrowser.Utilities.ThemeManager.ApplyFromSettings();

            // Handle JumpList command line arguments
            var args = e.Args;
            if (args.Length > 0)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--url" && i + 1 < args.Length)
                        _startupUrl = args[i + 1].Trim('"');
                    else if (args[i] == "--new-tab")
                        _startupUrl = "internal://newtab";
                    // VS Code Live Server / bare URL
                    else if (_startupUrl == null && (
                        args[i].StartsWith("http://") || args[i].StartsWith("https://") ||
                        args[i].StartsWith("file://")  || args[i].EndsWith(".html") ||
                        args[i].EndsWith(".htm")))
                        _startupUrl = args[i].Trim('"');
                }
            }
        }

        internal static string? _startupUrl;
    }
}
