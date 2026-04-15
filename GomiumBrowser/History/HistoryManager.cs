using System;
using System.Collections.Generic;
using System.Linq;
using GomiumBrowser.Models;
using GomiumBrowser.Utilities;

namespace GomiumBrowser.History
{
    public class HistoryManager
    {
        private static HistoryManager? _instance;
        public static HistoryManager Instance => _instance ??= new HistoryManager(ProfileManager.IsGuestMode);

        private List<HistoryItem> _history;
        private const int MaxEntries = 10_000;

        private readonly bool _isGuest;

        private HistoryManager(bool isGuest)
        {
            _isGuest = isGuest;
            if (isGuest) { _history = new List<HistoryItem>(); return; }

            _history = JsonStorage.LoadList<HistoryItem>(AppPaths.HistoryFile);
            bool needsSave = false;
            foreach (var h in _history.Where(h => string.IsNullOrEmpty(h.Id)))
            { h.Id = Guid.NewGuid().ToString(); needsSave = true; }
            if (needsSave) Save();
        }

        public static void Reload(bool isGuest = false) => _instance = new HistoryManager(isGuest);

        public void ClearAndDelete()
        {
            _history.Clear();
            try { if (System.IO.File.Exists(AppPaths.HistoryFile)) System.IO.File.Delete(AppPaths.HistoryFile); } catch { }
        }

        public IReadOnlyList<HistoryItem> GetAll() =>
            _history.OrderByDescending(h => h.VisitedAt).ToList().AsReadOnly();

        public IEnumerable<HistoryItem> Search(string query)
        {
            query = query.ToLowerInvariant();
            return _history
                .Where(h => h.Title.ToLowerInvariant().Contains(query) ||
                             h.Url.ToLowerInvariant().Contains(query))
                .OrderByDescending(h => h.VisitedAt);
        }

        public void AddVisit(string url, string title, string faviconUrl = "")
        {
            if (string.IsNullOrWhiteSpace(url) || UrlHelper.IsInternalPage(url)) return;
            var existing = _history.FirstOrDefault(h => h.Url == url);
            if (existing != null)
            {
                existing.Title = title; existing.VisitedAt = DateTime.Now;
                existing.VisitCount++; existing.FaviconUrl = faviconUrl;
            }
            else _history.Add(new HistoryItem { Url = url, Title = title, FaviconUrl = faviconUrl });

            if (_history.Count > MaxEntries)
                _history = _history.OrderByDescending(h => h.VisitedAt).Take(MaxEntries).ToList();
            Save();
        }

        public void Remove(string id) { _history.RemoveAll(h => h.Id == id); Save(); }
        public void Clear() { _history.Clear(); Save(); }

        // Never write to disk in guest/incognito mode
        private void Save()
        {
            if (ProfileManager.IsGuestMode) return;
            JsonStorage.SaveList(AppPaths.HistoryFile, _history);
        }
    }
}
