using System;
using Newtonsoft.Json;

namespace GomiumBrowser.UpdateSystem
{
    public class UpdateInfo
    {
        [JsonProperty("tag_name")]
        public string TagName { get; set; } = "";

        [JsonProperty("name")]
        public string ReleaseName { get; set; } = "";

        [JsonProperty("body")]
        public string ReleaseNotes { get; set; } = "";

        [JsonProperty("published_at")]
        public DateTime PublishedAt { get; set; }

        [JsonProperty("html_url")]
        public string ReleaseUrl { get; set; } = "";

        [JsonProperty("assets")]
        public UpdateAsset[] Assets { get; set; } = Array.Empty<UpdateAsset>();

        public string Version => TagName.TrimStart('v');

        [JsonProperty("minimum_supported_version")]
        public string? MinimumSupportedVersion { get; set; }

        public bool IsCompatibilityBreaking =>
            !string.IsNullOrEmpty(MinimumSupportedVersion) &&
            TryParseVersion(MinimumSupportedVersion, out var min) &&
            TryParseVersion(UpdateManager.CurrentVersion, out var cur) &&
            min > cur;

        private static bool TryParseVersion(string v, out Version ver)
        {
            try { ver = new Version(v); return true; }
            catch { ver = new Version(0, 0); return false; }
        }
    }

    public class UpdateAsset
    {
        [JsonProperty("name")]
        public string Name { get; set; } = "";

        [JsonProperty("browser_download_url")]
        public string DownloadUrl { get; set; } = "";

        [JsonProperty("size")]
        public long Size { get; set; }
    }

    public enum UpdateStatus
    {
        Unknown,
        Checking,
        UpToDate,
        UpdateAvailable,
        CriticalUpdate,
        Error
    }
}
