using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using GomiumBrowser.Bookmarks;
using GomiumBrowser.History;
using GomiumBrowser.Models;

namespace GomiumBrowser.Utilities
{
    public static class ProfileManager
    {
        private static string ProfilesFile =>
            Path.Combine(AppPaths.AppDataRoot, "profiles.json");

        private static string ActiveProfileFile =>
            Path.Combine(AppPaths.AppDataRoot, "active_profile.txt");

        private static UserProfile? _current;
        public static UserProfile Current => _current ??= LoadCurrent();

        // Guest = incognito: nothing saved to disk
        public static bool IsGuestMode => _current?.IsGuest == true;

        // ── All profiles ──────────────────────────────────────────────
        public static List<UserProfile> GetAllProfiles()
        {
            var list = JsonStorage.LoadList<UserProfile>(ProfilesFile);
            foreach (var p in list.Where(p => string.IsNullOrEmpty(p.Id)))
                p.Id = Guid.NewGuid().ToString();
            return list;
        }

        private static void SaveAllProfiles(List<UserProfile> profiles)
            => JsonStorage.SaveList(ProfilesFile, profiles);

        public static string ProfileFolderName(UserProfile p)
        {
            var key = string.IsNullOrEmpty(p.Email) ? p.Id : p.Email;
            return Regex.Replace(key, @"[\\/:*?""<>|]", "_");
        }

        // ── Load active profile on startup ────────────────────────────
        private static UserProfile LoadCurrent()
        {
            var activeId = File.Exists(ActiveProfileFile)
                ? File.ReadAllText(ActiveProfileFile).Trim() : null;

            if (!string.IsNullOrEmpty(activeId) && activeId != "guest")
            {
                var found = GetAllProfiles().FirstOrDefault(p => p.Id == activeId);
                if (found != null)
                {
                    AppPaths.SetActiveProfile(ProfileFolderName(found));
                    return found;
                }
            }
            return MakeGuest();
        }

        private static UserProfile MakeGuest() =>
            new UserProfile { Name = "Guest", Email = string.Empty,
                              AvatarColor = "#FF5F6368", IsGuest = true, IsSignedIn = false };

        // ── Switch to a saved profile (loads that profile's data) ─────
        public static void SwitchTo(UserProfile profile)
        {
            // First, point AppPaths at the new profile's folder
            AppPaths.SetActiveProfile(ProfileFolderName(profile));
            File.WriteAllText(ActiveProfileFile, profile.Id);
            profile.IsGuest = false;
            _current = profile;
            // Reload managers — pass isGuest=false so they load from disk
            HistoryManager.Reload(isGuest: false);
            BookmarkManager.Reload(isGuest: false);
        }

        // ── Guest / incognito mode ─────────────────────────────────────
        public static void SwitchToGuest()
        {
            AppPaths.SetActiveProfile(null);
            File.WriteAllText(ActiveProfileFile, "guest");
            _current = MakeGuest();
            // Reload with empty in-memory lists; nothing written to disk
            HistoryManager.Reload(isGuest: true);
            BookmarkManager.Reload(isGuest: true);
        }

        // ── Add new profile ────────────────────────────────────────────
        public static UserProfile AddProfile(string name, string email, string color)
        {
            var profile = new UserProfile
            {
                Id          = Guid.NewGuid().ToString(),
                Name        = name,
                Email       = email,
                AvatarColor = color,
                IsSignedIn  = !string.IsNullOrEmpty(email),
                IsGuest     = false,
                CreatedAt   = DateTime.Now
            };
            var all = GetAllProfiles();
            all.Add(profile);
            SaveAllProfiles(all);
            return profile;
        }

        // ── Update existing profile ────────────────────────────────────
        public static void UpdateProfile(UserProfile updated)
        {
            var all = GetAllProfiles();
            var idx = all.FindIndex(p => p.Id == updated.Id);
            if (idx >= 0) all[idx] = updated; else all.Add(updated);
            SaveAllProfiles(all);
            if (_current?.Id == updated.Id) _current = updated;
        }

        // ── Delete profile — removes list entry AND wipes data folder ──
        public static void DeleteProfile(UserProfile profile)
        {
            // 1. Remove from profile list FIRST
            var all = GetAllProfiles();
            all.RemoveAll(p => p.Id == profile.Id);
            SaveAllProfiles(all);

            // 2. Wipe the profile's data folder from disk
            try
            {
                var folderName = ProfileFolderName(profile);
                var dir = Path.Combine(AppPaths.AppDataRoot, "profiles", folderName);
                if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
            }
            catch { }

            // 3. If we deleted the active profile → switch to guest
            if (_current?.Id == profile.Id)
            {
                SwitchToGuest();
            }
            else
            {
                // Restore active profile's data path (wasn't changed)
                if (_current != null && !_current.IsGuest)
                    AppPaths.SetActiveProfile(ProfileFolderName(_current));
                else
                    AppPaths.SetActiveProfile(null);
                HistoryManager.Reload(isGuest: false);
                BookmarkManager.Reload(isGuest: false);
            }
        }
    }
}
