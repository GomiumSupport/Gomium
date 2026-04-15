namespace GomiumBrowser.Models
{
    /// <summary>
    /// Persistent user preferences stored as JSON.
    /// </summary>
    public class BrowserSettings
    {
        public string HomePage { get; set; } = "https://www.google.com";
        public string DefaultSearchEngine { get; set; } = "Google";
        public string SearchEngineUrl { get; set; } = "https://www.google.com/search?q=";
        public string DownloadFolder { get; set; } = string.Empty;
        public string NewTabBackground { get; set; } = "none";
        public bool IsFirstRun
        { get; set; } = true;
        public bool DefaultBrowserAsked  { get; set; } = true;
        public bool IsDarkMode { get; set; } = false;
        public bool ShowBookmarksBar { get; set; } = true;
        public bool BlockPopups { get; set; } = true;
        public bool BlockAds { get; set; } = false;
        public bool WarnDangerousDownloads { get; set; } = true;
        public string NewTabPage { get; set; } = "internal://newtab";
        public string AccentColor { get; set; } = "#FF1A73E8";
    }
}
