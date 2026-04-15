using System.Collections.Generic;
using System.IO;
using System.Linq;
using GomiumBrowser.Models;
using GomiumBrowser.Utilities;

namespace GomiumBrowser.Bookmarks
{
    public class BookmarkManager
    {
        private static BookmarkManager? _instance;
        public static BookmarkManager Instance => _instance ??= new BookmarkManager(ProfileManager.IsGuestMode);

        private List<BookmarkItem> _bookmarks;

        private readonly bool _isGuest;

        private BookmarkManager(bool isGuest)
        {
            _isGuest   = isGuest;
            _bookmarks = isGuest
                ? new List<BookmarkItem>()
                : JsonStorage.LoadList<BookmarkItem>(AppPaths.BookmarksFile);
        }

        public static void Reload(bool isGuest = false) => _instance = new BookmarkManager(isGuest);

        public void ClearAndDelete()
        {
            _bookmarks.Clear();
            try { if (File.Exists(AppPaths.BookmarksFile)) File.Delete(AppPaths.BookmarksFile); } catch { }
        }

        public IReadOnlyList<BookmarkItem> GetAll() => _bookmarks.AsReadOnly();
        public IEnumerable<BookmarkItem> GetByFolder(string folder) =>
            _bookmarks.Where(b => b.FolderName == folder);
        public bool IsBookmarked(string url) => _bookmarks.Any(b => b.Url == url);
        public BookmarkItem? GetByUrl(string url) => _bookmarks.FirstOrDefault(b => b.Url == url);

        public void Add(BookmarkItem item)
        {
            if (!IsBookmarked(item.Url)) { _bookmarks.Add(item); Save(); }
        }
        public void Remove(string id) { _bookmarks.RemoveAll(b => b.Id == id); Save(); }
        public void Update(BookmarkItem item)
        {
            var e = _bookmarks.FirstOrDefault(b => b.Id == item.Id);
            if (e != null) { e.Title = item.Title; e.Url = item.Url; e.FolderName = item.FolderName; Save(); }
        }
        public void RemoveByUrl(string url) { _bookmarks.RemoveAll(b => b.Url == url); Save(); }

        // Never write to disk in guest/incognito mode
        private void Save()
        {
            if (ProfileManager.IsGuestMode) return;
            JsonStorage.SaveList(AppPaths.BookmarksFile, _bookmarks);
        }
    }
}
