using System;
using System.IO;

namespace GomiumBrowser.Utilities
{
    /// <summary>
    /// Centralised file-system path management.
    /// When a profile is active, data lives under profiles/{email}/
    /// When no profile (guest), data lives in the root AppData folder.
    /// </summary>
    public static class AppPaths
    {
        public static string AppDataRoot =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GomiumBrowser");

        // ── Active profile data root ──────────────────────────────────
        // Null = guest mode (uses AppDataRoot directly)
        private static string? _profileDataRoot;

        public static void SetActiveProfile(string? profileId)
        {
            if (string.IsNullOrWhiteSpace(profileId))
                _profileDataRoot = null;
            else
            {
                _profileDataRoot = Path.Combine(AppDataRoot, "profiles", profileId);
                Directory.CreateDirectory(_profileDataRoot);
            }
        }

        public static string DataRoot => _profileDataRoot ?? AppDataRoot;

        // ── Per-profile data files ────────────────────────────────────
        public static string BookmarksFile => Path.Combine(DataRoot, "bookmarks.json");
        public static string HistoryFile   => Path.Combine(DataRoot, "history.json");
        public static string DownloadsFile => Path.Combine(DataRoot, "downloads.json");

        // ── Global (not per-profile) ──────────────────────────────────
        public static string SettingsFile   => Path.Combine(AppDataRoot, "settings.json");
        public static string ProfileFile    => Path.Combine(AppDataRoot, "profile.json");
        public static string WebView2DataDir => Path.Combine(AppDataRoot, "WebView2Data");

        public static string DefaultDownloadFolder =>
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) is string home
                ? Path.Combine(home, "Downloads")
                : AppDataRoot;

        public static void EnsureDirectoriesExist()
        {
            Directory.CreateDirectory(AppDataRoot);
            Directory.CreateDirectory(Path.Combine(AppDataRoot, "profiles"));
            Directory.CreateDirectory(WebView2DataDir);
        }
    }
}
