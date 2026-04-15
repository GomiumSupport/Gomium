using System;
using System.Diagnostics;
using System.Windows;
using GomiumBrowser.UpdateSystem;

namespace GomiumBrowser.UI.Dialogs
{
    public partial class UpdateDialog : Window
    {
        public UpdateDialog() { InitializeComponent(); }

        private async void Window_Loaded(object s, RoutedEventArgs e)
        {
            ShowPanel("checking");
            HeaderTitle.Text = "Checking for Updates...";
            HeaderSub.Text   = $"Gomium Browser v{UpdateManager.CurrentVersion}";

            var info = await UpdateManager.Instance.CheckAsync();

            if (info == null)
            {
                ShowPanel("error");
                HeaderTitle.Text = "Could not check for updates";
                return;
            }

            if (UpdateManager.IsNewerVersion(info.Version, UpdateManager.CurrentVersion))
            {
                ShowPanel(info.IsCompatibilityBreaking ? "critical" : "update");
                HeaderTitle.Text  = info.IsCompatibilityBreaking
                    ? "⚠ Critical Update Required"
                    : "Update Available";
                UpdateTitle.Text = $"Version {info.Version} is available";
                UpdateDesc.Text  = info.IsCompatibilityBreaking
                    ? $"Version {info.Version} contains critical fixes. Your current version ({UpdateManager.CurrentVersion}) may have compatibility issues with modern websites if you don't update.\n\n{info.ReleaseNotes}"
                    : $"A new version of Gomium Browser is ready.\n\n{info.ReleaseNotes}";
                BtnAction.Content = "Download Update";
                if (info.IsCompatibilityBreaking)
                    UpdateBannerCritical.Visibility = Visibility.Visible;
            }
            else
            {
                ShowPanel("uptodate");
                HeaderTitle.Text  = "You're up to date!";
                VersionLabel.Text = $"Gomium Browser v{UpdateManager.CurrentVersion} is the latest version.";
                BtnAction.Content = "Check Again";
            }
        }

        private void ShowPanel(string panel)
        {
            PanelChecking.Visibility = panel == "checking" ? Visibility.Visible : Visibility.Collapsed;
            PanelUpToDate.Visibility = panel == "uptodate" ? Visibility.Visible : Visibility.Collapsed;
            PanelUpdate.Visibility   = (panel == "update" || panel == "critical")
                ? Visibility.Visible : Visibility.Collapsed;
            PanelError.Visibility    = panel == "error"    ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void BtnAction_Click(object s, RoutedEventArgs e)
        {
            if (BtnAction.Content as string == "Download Update")
            {
                var url = UpdateManager.Instance.LatestInfo?.ReleaseUrl
                       ?? UpdateManager.GitHubReleasesPageUrl;
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
                catch { }
                Close();
            }
            else
            {
                ShowPanel("checking");
                HeaderTitle.Text = "Checking for Updates...";
                await Window_LoadedAsync();
            }
        }

        private async System.Threading.Tasks.Task Window_LoadedAsync()
            => Window_Loaded(this, new RoutedEventArgs());

        private void BtnClose_Click(object s, RoutedEventArgs e) => Close();
    }
}
