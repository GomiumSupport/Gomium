using System.Linq;
using System.Windows;
using System.Windows.Controls;
using GomiumBrowser.Downloads;
using GomiumBrowser.Models;

namespace GomiumBrowser.Pages
{
    public partial class DownloadsPage : Page
    {
        public DownloadsPage()
        {
            InitializeComponent();
            var downloads = DownloadManager.Instance.Downloads;
            DownloadList.ItemsSource = downloads;
            // Update empty state whenever list changes
            downloads.CollectionChanged += (_, __) => UpdateEmptyState();
            UpdateEmptyState();
        }

        private void UpdateEmptyState()
        {
            EmptyState.Visibility = DownloadManager.Instance.Downloads.Count == 0
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Cancel_Click(object s, RoutedEventArgs e)
        {
            if (s is Button btn && btn.Tag is string id)
            {
                DownloadManager.Instance.CancelDownload(id);
            }
        }

        private void Remove_Click(object s, RoutedEventArgs e)
        {
            if (s is Button btn && btn.Tag is string id)
            {
                DownloadManager.Instance.RemoveDownload(id);
                UpdateEmptyState();
            }
        }

        private void ClearAll_Click(object s, RoutedEventArgs e)
        {
            // Only remove completed/failed — leave in-progress ones
            var toRemove = DownloadManager.Instance.Downloads
                .Where(d => d.State != DownloadState.InProgress)
                .ToList();
            foreach (var d in toRemove)
                DownloadManager.Instance.RemoveDownload(d.Id);
            UpdateEmptyState();
        }
    }
}
