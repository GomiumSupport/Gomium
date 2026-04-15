using System;

namespace GomiumBrowser.Models
{
    /// <summary>
    /// Represents one browsing history entry.
    /// </summary>
    public class HistoryItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string FaviconUrl { get; set; } = string.Empty;
        public DateTime VisitedAt { get; set; } = DateTime.Now;
        public int VisitCount { get; set; } = 1;
    }
}
