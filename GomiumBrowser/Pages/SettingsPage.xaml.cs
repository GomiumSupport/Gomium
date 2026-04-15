using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using GomiumBrowser.History;
using GomiumBrowser.Settings;

namespace GomiumBrowser.Pages
{
    public partial class SettingsPage : Page
    {
        public SettingsPage()
        {
            InitializeComponent();
            LoadValues();
        }

        private void LoadValues()
        {
            try
            {
                var cfg = SettingsManager.Instance.Settings;

                HomePageBox.Text         = cfg.HomePage ?? "https://www.google.com";
                DownloadFolderBox.Text   = string.IsNullOrEmpty(cfg.DownloadFolder)
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads")
                    : cfg.DownloadFolder;
                PopupBlockerToggle.IsChecked = cfg.BlockPopups;
                AdBlockerToggle.IsChecked    = cfg.BlockAds;
                BookmarksBarToggle.IsChecked = cfg.ShowBookmarksBar;

                SearchEngineBox.SelectedIndex = (cfg.DefaultSearchEngine ?? "Google") switch
                {
                    "Bing"       => 1,
                    "DuckDuckGo" => 2,
                    _            => 0
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("SettingsPage.LoadValues error: " + ex);
            }
        }

        // Sidebar nav
        private void NavGeneral_Click(object s, RoutedEventArgs e)    => ScrollTo(SectionGeneral);
        private void NavAppearance_Click(object s, RoutedEventArgs e) => ScrollTo(SectionPrivacy);
        private void NavPrivacy_Click(object s, RoutedEventArgs e)    => ScrollTo(SectionPrivacy);
        private void NavDownloads_Click(object s, RoutedEventArgs e)  => ScrollTo(SectionDownloads);

        private void ScrollTo(FrameworkElement target)
        {
            try
            {
                target.BringIntoView();
                var transform = target.TransformToAncestor(SettingsScroll);
                var pos = transform.Transform(new Point(0, 0));
                SettingsScroll.ScrollToVerticalOffset(SettingsScroll.VerticalOffset + pos.Y - 24);
            }
            catch { target.BringIntoView(); }
        }

        private void Save_Click(object s, RoutedEventArgs e)
        {
            try
            {
                var cfg = SettingsManager.Instance.Settings;
                cfg.HomePage         = HomePageBox.Text.Trim();
                cfg.DownloadFolder   = DownloadFolderBox.Text.Trim();
                cfg.ShowBookmarksBar = BookmarksBarToggle.IsChecked == true;
                cfg.BlockPopups      = PopupBlockerToggle.IsChecked  == true;
                cfg.BlockAds         = AdBlockerToggle.IsChecked     == true;

                switch (SearchEngineBox.SelectedIndex)
                {
                    case 1:
                        cfg.DefaultSearchEngine = "Bing";
                        cfg.SearchEngineUrl     = "https://www.bing.com/search?q=";
                        break;
                    case 2:
                        cfg.DefaultSearchEngine = "DuckDuckGo";
                        cfg.SearchEngineUrl     = "https://duckduckgo.com/?q=";
                        break;
                    default:
                        cfg.DefaultSearchEngine = "Google";
                        cfg.SearchEngineUrl     = "https://www.google.com/search?q=";
                        break;
                }

                if (!string.IsNullOrEmpty(cfg.DownloadFolder))
                    try { Directory.CreateDirectory(cfg.DownloadFolder); } catch { }

                SettingsManager.Instance.Save();

                if (Application.Current?.MainWindow is UI.MainWindow mw)
                    mw.RefreshBookmarksBar();

                SaveBtn.Content = "Saved ✓";
                var timer = new System.Windows.Threading.DispatcherTimer
                    { Interval = TimeSpan.FromSeconds(1.5) };
                timer.Tick += (_, __) => { SaveBtn.Content = "Save settings"; timer.Stop(); };
                timer.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving settings: " + ex.Message, "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearData_Click(object s, RoutedEventArgs e)
        {
            if (MessageBox.Show("Clear all browsing history?", "Gomium",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                HistoryManager.Instance.Clear();
                MessageBox.Show("History cleared.", "Gomium",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void BrowseFolder_Click(object s, RoutedEventArgs e)
        {
            using var dlg = new System.Windows.Forms.FolderBrowserDialog
            {
                Description  = "Select download folder",
                SelectedPath = DownloadFolderBox.Text
            };
            if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                DownloadFolderBox.Text = dlg.SelectedPath;
        }
    }
}
