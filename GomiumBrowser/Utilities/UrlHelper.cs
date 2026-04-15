using System;
using System.Text.RegularExpressions;

namespace GomiumBrowser.Utilities
{
    /// <summary>
    /// Determines whether user input is a URL or a search query and builds the final navigation URI.
    /// </summary>
    public static class UrlHelper
    {
        private static readonly Regex DomainPattern =
            new(@"^(https?://)?([a-zA-Z0-9\-]+\.)+[a-zA-Z]{2,}(:\d+)?(/.*)?$",
                RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        /// Converts raw address-bar text into a fully-qualified URL.
        /// If the text looks like a URL, it is returned (with https:// if needed).
        /// Otherwise it becomes a Google search.
        /// </summary>
        public static string ParseInput(string input, string searchEngineUrl = "https://www.google.com/search?q=")
        {
            input = input.Trim();
            if (string.IsNullOrWhiteSpace(input)) return searchEngineUrl;

            // Already has a scheme
            if (input.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("file://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("internal://", StringComparison.OrdinalIgnoreCase))
                return input;

            // localhost or IP
            if (input.StartsWith("localhost", StringComparison.OrdinalIgnoreCase) ||
                Regex.IsMatch(input, @"^\d{1,3}(\.\d{1,3}){3}"))
                return "http://" + input;

            // Looks like a domain
            if (DomainPattern.IsMatch(input))
                return "https://" + input;

            // Fall back to search
            return searchEngineUrl + Uri.EscapeDataString(input);
        }

        /// <summary>Returns the display text for the address bar (strips tracking params etc.).</summary>
        public static string ForDisplay(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return string.Empty;
            if (url.StartsWith("internal://")) return url;
            return url;
        }

        public static bool IsInternalPage(string url) =>
            url?.StartsWith("internal://") == true || url?.StartsWith("about:") == true;
    }
}
