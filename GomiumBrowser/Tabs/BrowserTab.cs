using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GomiumBrowser.Tabs
{
    /// <summary>
    /// View-model representing one browser tab. Notifies the UI of property changes.
    /// </summary>
    public class BrowserTab : INotifyPropertyChanged
    {
        private string _title = "New Tab";
        private string _url = string.Empty;
        private bool _isLoading;
        private bool _isSelected;
        private ImageSource? _favicon;
        private double _loadProgress;

        public string Id { get; } = Guid.NewGuid().ToString();

        public string Title
        {
            get => _title;
            set { _title = string.IsNullOrWhiteSpace(value) ? "New Tab" : value; OnPropertyChanged(); }
        }

        public string Url
        {
            get => _url;
            set { _url = value; OnPropertyChanged(); }
        }

        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        public ImageSource? Favicon
        {
            get => _favicon;
            set { _favicon = value; OnPropertyChanged(); }
        }

        public double LoadProgress
        {
            get => _loadProgress;
            set { _loadProgress = value; OnPropertyChanged(); }
        }

        /// <summary>The WebView2 host control for this tab. Created lazily.</summary>
        public UI.Controls.BrowserTabContent? Content { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
