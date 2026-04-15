namespace GomiumBrowser.Models
{
    /// <summary>A single row in the omnibox autocomplete dropdown.</summary>
    public class OmniboxSuggestion
    {
        public enum SuggestionKind { Search, Url, History, Bookmark }
        public SuggestionKind Kind    { get; set; }
        public string          Text   { get; set; } = string.Empty;
        public string          Detail { get; set; } = string.Empty;
        /// <summary>Actual URL or search query to navigate to.</summary>
        public string          Target { get; set; } = string.Empty;
        /// <summary>MDL2 icon glyph.</summary>
        public string          Icon   { get; set; } = "\uE721";
    }
}
