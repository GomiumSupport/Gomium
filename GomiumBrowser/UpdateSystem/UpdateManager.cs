using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using GomiumBrowser.Settings;
using Newtonsoft.Json;

namespace GomiumBrowser.UpdateSystem
{
    public class UpdateManager
    {
        // ── CONFIG: Change these when you create your GitHub repo ──
        public const string CurrentVersion        = "1.1.0";
        public const string GitHubOwner           = "omchobeg";
        public const string GitHubRepo            = "GomiumBrowser";
        public const string GitHubApiUrl          = $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";
        public const string GitHubReleasesPageUrl = $"https://github.com/{GitHubOwner}/{GitHubRepo}/releases";

        // How often to check (hours)
        private const int CheckIntervalHours = 6;

        // ─────────────────────────────────────────────────────────────
        public static UpdateManager Instance { get; } = new();

        public UpdateStatus Status      { get; private set; } = UpdateStatus.Unknown;
        public UpdateInfo?  LatestInfo  { get; private set; }
        public string       LastError   { get; private set; } = "";

        public event EventHandler<UpdateInfo>? UpdateAvailable;
        public event EventHandler<UpdateInfo>? CriticalUpdateRequired;

        private readonly DispatcherTimer _timer;
        private static readonly HttpClient _http = new()
        {
            Timeout = TimeSpan.FromSeconds(10),
            DefaultRequestHeaders = { { "User-Agent", $"GomiumBrowser/{CurrentVersion}" } }
        };

        private UpdateManager()
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromHours(CheckIntervalHours) };
            _timer.Tick += async (_, __) => await CheckAsync();
        }

        public void StartAutoCheck()
        {
            _timer.Start();
            // First check after 10 seconds
            var startup = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
            startup.Tick += async (_, __) =>
            {
                startup.Stop();
                await CheckAsync();
            };
            startup.Start();
        }

        public async Task<UpdateInfo?> CheckAsync()
        {
            Status = UpdateStatus.Checking;
            try
            {
                var json     = await _http.GetStringAsync(GitHubApiUrl);
                var info     = JsonConvert.DeserializeObject<UpdateInfo>(json);
                if (info == null) { Status = UpdateStatus.Error; return null; }

                LatestInfo = info;
                var latest  = info.Version;
                var current = CurrentVersion;

                bool isNewer = IsNewerVersion(latest, current);

                if (!isNewer)
                {
                    Status = UpdateStatus.UpToDate;
                    return info;
                }

                // Save last seen version to settings
                var cfg = SettingsManager.Instance.Settings;

                if (info.IsCompatibilityBreaking)
                {
                    Status = UpdateStatus.CriticalUpdate;
                    Application.Current.Dispatcher.BeginInvoke(() =>
                        CriticalUpdateRequired?.Invoke(this, info));
                }
                else
                {
                    Status = UpdateStatus.UpdateAvailable;
                    Application.Current.Dispatcher.BeginInvoke(() =>
                        UpdateAvailable?.Invoke(this, info));
                }

                return info;
            }
            catch (Exception ex)
            {
                Status    = UpdateStatus.Error;
                LastError = ex.Message;
                return null;
            }
        }

        public static bool IsNewerVersion(string latest, string current)
        {
            try { return new Version(latest) > new Version(current); }
            catch { return false; }
        }
    }
}
