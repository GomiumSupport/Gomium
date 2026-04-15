using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using GomiumBrowser.Models;
using GomiumBrowser.Utilities;

namespace GomiumBrowser.Downloads
{
    public class DownloadManager
    {
        private static DownloadManager? _instance;
        public static DownloadManager Instance => _instance ??= new DownloadManager();

        public ObservableCollection<DownloadItem> Downloads { get; } = new();

        private static Dispatcher UI => Application.Current.Dispatcher;

        private DownloadManager()
        {
            // Enable cross-thread collection access for bindings
            System.Windows.Data.BindingOperations.EnableCollectionSynchronization(
                Downloads, Downloads);
        }

        public DownloadItem CreateDownload(string url, string fileName)
        {
            var settings = Settings.SettingsManager.Instance.Settings;
            var folder   = string.IsNullOrEmpty(settings.DownloadFolder)
                ? AppPaths.DefaultDownloadFolder
                : settings.DownloadFolder;
            Directory.CreateDirectory(folder);

            var item = new DownloadItem
            {
                SourceUrl = url,
                FileName  = fileName,
                SavePath  = Path.Combine(folder, fileName),
                State     = DownloadState.InProgress
            };

            // Always modify collection on UI thread
            UI.Invoke(() => Downloads.Insert(0, item));
            return item;
        }

        public void CompleteDownload(string id) => UI.Invoke(() =>
        {
            foreach (var d in Downloads)
                if (d.Id == id) { d.State = DownloadState.Completed; d.CompletedAt = DateTime.Now; break; }
        });

        public void FailDownload(string id) => UI.Invoke(() =>
        {
            foreach (var d in Downloads)
                if (d.Id == id) { d.State = DownloadState.Failed; break; }
        });

        public void CancelDownload(string id) => UI.Invoke(() =>
        {
            foreach (var d in Downloads)
                if (d.Id == id) { d.State = DownloadState.Cancelled; break; }
        });

        public void RemoveDownload(string id) => UI.Invoke(() =>
        {
            var item = Downloads.FirstOrDefault(d => d.Id == id);
            if (item != null) Downloads.Remove(item);
        });
    }
}
