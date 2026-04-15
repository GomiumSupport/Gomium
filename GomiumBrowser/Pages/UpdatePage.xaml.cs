using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using GomiumBrowser.UpdateSystem;

namespace GomiumBrowser.Pages
{
    public partial class UpdatePage : Page
    {
        public UpdatePage() { InitializeComponent(); }

        private async void Page_Loaded(object s, RoutedEventArgs e)
        {
            StatusLabel.Text = $"Current version: {UpdateManager.CurrentVersion}";
            ShowPanel("checking");
            HeaderTitle.Text = "Checking for updates...";

            var info = await UpdateManager.Instance.CheckAsync();

            if (info == null)
            {
                ShowPanel("error");
                HeaderTitle.Text = "Update check failed";
                return;
            }

            StatusLabel.Text = $"Last checked: {DateTime.Now:HH:mm}  |  Current: v{UpdateManager.CurrentVersion}";

            if (!UpdateManager.IsNewerVersion(info.Version, UpdateManager.CurrentVersion))
            {
                ShowPanel("uptodate");
                HeaderTitle.Text = "Gomium is up to date";
                UpToDateLabel.Text = $"Gomium Browser v{UpdateManager.CurrentVersion} is up to date";
                VersionInfoLabel.Text = $"You have the latest version. No updates are available.";
                return;
            }

            // Update available
            ShowPanel("update");

            if (info.IsCompatibilityBreaking)
            {
                HeaderTitle.Text = "Important update available";
                CriticalBanner.Visibility = Visibility.Visible;
                CriticalText.Text = $"This update is required. Version {info.Version} contains " +
                    "critical fixes. Your browser may not display some websites correctly without it.";
            }
            else
            {
                HeaderTitle.Text = "Updates are available for your computer";
            }

            HeaderSub.Text = $"Gomium Browser v{info.Version}";
            UpdateNameLabel.Text = $"Gomium Browser {info.Version}";
            UpdateDescLabel.Text = string.IsNullOrWhiteSpace(info.ReleaseNotes)
                ? "This update includes stability improvements and new features."
                : info.ReleaseNotes.Length > 200
                    ? info.ReleaseNotes[..200] + "..."
                    : info.ReleaseNotes;
            ReleaseNotesLabel.Text = info.ReleaseNotes;
            UpdateSizeLabel.Text = "~15 MB";
            BtnInstall.Visibility = Visibility.Visible;
        }

        private void ShowPanel(string panel)
        {
            PanelChecking.Visibility = panel == "checking" ? Visibility.Visible : Visibility.Collapsed;
            PanelUpToDate.Visibility = panel == "uptodate" ? Visibility.Visible : Visibility.Collapsed;
            PanelUpdate.Visibility   = panel == "update"   ? Visibility.Visible : Visibility.Collapsed;
            PanelError.Visibility    = panel == "error"    ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void BtnAction_Click(object s, RoutedEventArgs e)
        {
            BtnInstall.Visibility = Visibility.Collapsed;
            ShowPanel("checking");
            HeaderTitle.Text = "Checking for updates...";
            var info = await UpdateManager.Instance.CheckAsync();
            Page_Loaded(s, new RoutedEventArgs());
        }

        private void BtnInstall_Click(object s, RoutedEventArgs e)
        {
            var url = UpdateManager.Instance.LatestInfo?.ReleaseUrl
                   ?? UpdateManager.GitHubReleasesPageUrl;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { }
        }
    }
}
