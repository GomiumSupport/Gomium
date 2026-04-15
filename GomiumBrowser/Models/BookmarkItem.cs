using System;

namespace GomiumBrowser.Models
{
    /// <summary>
    /// Represents a single bookmark entry stored by the user.
    /// </summary>
    public class BookmarkItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string FaviconUrl { get; set; } = string.Empty;
        public DateTime DateAdded { get; set; } = DateTime.Now;
        public string FolderName { get; set; } = "Bookmarks Bar";
    }
}
