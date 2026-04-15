using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace GomiumBrowser.Models
{
    public class DownloadItem : INotifyPropertyChanged
    {
        private long   _bytesReceived;
        private long   _totalBytes;
        private DownloadState _state;
        private double _speedBps;      // bytes/sec, updated externally
        private DateTime _lastSpeedUpdate = DateTime.Now;
        private long   _lastBytes;

        public string Id         { get; set; } = Guid.NewGuid().ToString();
        public string FileName   { get; set; } = string.Empty;
        public string SourceUrl  { get; set; } = string.Empty;
        public string SavePath   { get; set; } = string.Empty;
        public DateTime StartedAt   { get; set; } = DateTime.Now;
        public DateTime? CompletedAt { get; set; }

        public long BytesReceived
        {
            get => _bytesReceived;
            set
            {
                _bytesReceived = value;

                // Calculate speed (throttled to every 500ms)
                var now     = DateTime.Now;
                var elapsed = (now - _lastSpeedUpdate).TotalSeconds;
                if (elapsed >= 0.5)
                {
                    _speedBps        = (value - _lastBytes) / elapsed;
                    _lastBytes       = value;
                    _lastSpeedUpdate = now;
                }

                // Fire all at once — caller must be on UI thread
                OnPropertyChanged();
                OnPropertyChanged(nameof(ProgressPercent));
                OnPropertyChanged(nameof(ProgressBarWidth));
                OnPropertyChanged(nameof(FormattedSize));
                OnPropertyChanged(nameof(StatusText));
            }
        }

        public long TotalBytes
        {
            get => _totalBytes;
            set
            {
                _totalBytes = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ProgressPercent));
                OnPropertyChanged(nameof(ProgressBarWidth));
                OnPropertyChanged(nameof(FormattedSize));
                OnPropertyChanged(nameof(StatusText));
            }
        }

        public DownloadState State
        {
            get => _state;
            set
            {
                _state = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(StateIcon));
                OnPropertyChanged(nameof(StateIconColor));
                OnPropertyChanged(nameof(IsInProgress));
                OnPropertyChanged(nameof(StatusText));
            }
        }

        // ── Computed display properties ───────────────────────────────
        public double ProgressPercent =>
            TotalBytes > 0 ? (double)BytesReceived / TotalBytes * 100.0 : 0;

        // Width for progress bar fill — used by both popup (230px) and downloads page
        public double ProgressBarWidth =>
            TotalBytes > 0 ? ProgressPercent / 100.0 * 300.0 : 0;

        public bool IsInProgress => State == DownloadState.InProgress;

        public string FormattedSize => TotalBytes > 0
            ? $"{FormatBytes(BytesReceived)} / {FormatBytes(TotalBytes)}"
            : FormatBytes(BytesReceived);

        public string SpeedText => _speedBps > 0 ? FormatBytes((long)_speedBps) + "/s" : string.Empty;

        public string EtaText
        {
            get
            {
                if (_speedBps <= 0 || TotalBytes <= 0) return string.Empty;
                var remaining = TotalBytes - BytesReceived;
                var seconds   = remaining / _speedBps;
                if (seconds < 60)  return $"{(int)seconds}s left";
                if (seconds < 3600) return $"{(int)(seconds / 60)}m left";
                return $"{seconds / 3600:F1}h left";
            }
        }

        public string StatusText
        {
            get
            {
                return State switch
                {
                    DownloadState.Completed  => $"Done · {FormatBytes(TotalBytes > 0 ? TotalBytes : BytesReceived)}",
                    DownloadState.Failed     => "Failed",
                    DownloadState.Cancelled  => "Cancelled",
                    DownloadState.InProgress => BuildProgressText(),
                    _ => string.Empty
                };
            }
        }

        private string BuildProgressText()
        {
            var parts = new System.Collections.Generic.List<string>();
            parts.Add(FormattedSize);
            if (!string.IsNullOrEmpty(SpeedText)) parts.Add(SpeedText);
            if (!string.IsNullOrEmpty(EtaText))   parts.Add(EtaText);
            return string.Join(" · ", parts);
        }

        public string FileIcon
        {
            get
            {
                var ext = System.IO.Path.GetExtension(FileName).ToLowerInvariant();
                return ext switch
                {
                    ".pdf"  => "\uEA90",
                    ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => "\uE8B7",
                    ".mp3" or ".wav" or ".flac" or ".aac" => "\uE8D6",
                    ".mp4" or ".mkv" or ".avi" or ".mov"  => "\uE714",
                    ".jpg" or ".jpeg" or ".png" or ".gif" or ".webp" => "\uEB9F",
                    ".exe" or ".msi" => "\uE756",
                    ".doc" or ".docx" => "\uE8A5",
                    ".xls" or ".xlsx" => "\uE9F9",
                    ".txt" => "\uE8A5",
                    _ => "\uE896"
                };
            }
        }

        public string StateIcon => State switch
        {
            DownloadState.Completed => "\uE73E",
            DownloadState.Failed    => "\uE783",
            DownloadState.Cancelled => "\uE711",
            _ => string.Empty
        };

        private static readonly SolidColorBrush BrushGreen  = MakeFrozen(0x0F, 0x7B, 0x0F);
        private static readonly SolidColorBrush BrushRed    = MakeFrozen(0xE5, 0x39, 0x35);
        private static readonly SolidColorBrush BrushGrey   = MakeFrozen(0x5F, 0x63, 0x68);
        private static SolidColorBrush MakeFrozen(byte r, byte g, byte b)
        {
            var br = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
            br.Freeze();
            return br;
        }
        public SolidColorBrush StateIconColor => State switch
        {
            DownloadState.Completed => BrushGreen,
            DownloadState.Failed    => BrushRed,
            _ => BrushGrey
        };

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1_073_741_824) return $"{bytes / 1_073_741_824.0:F1} GB";
            if (bytes >= 1_048_576)     return $"{bytes / 1_048_576.0:F1} MB";
            if (bytes >= 1024)          return $"{bytes / 1024.0:F1} KB";
            return $"{bytes} B";
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public enum DownloadState { InProgress, Paused, Completed, Cancelled, Failed }
}
