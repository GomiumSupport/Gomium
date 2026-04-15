using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using GomiumBrowser.Downloads;
using GomiumBrowser.History;
using GomiumBrowser.Models;
using GomiumBrowser.Tabs;
using GomiumBrowser.Utilities;
using Microsoft.Web.WebView2.Core;

namespace GomiumBrowser.UI.Controls
{
    public partial class BrowserTabContent : UserControl
    {
        public BrowserTab? Tab { get; private set; }

        private string _pendingUrl = string.Empty;
        private bool   _webViewReady;

        // ── Unified navigation stack ──────────────────────────────────
        // Tracks EVERY page visited in this tab (internal:// and web URLs alike).
        // This lets Back/Forward cross the boundary between the Gomium start page
        // and real web pages, exactly like Chrome does.
        private readonly List<string> _navStack  = new();
        private int                   _navIndex  = -1;  // current position in stack
        private bool                  _navSuppressAdd;  // true while GoBack/GoForward in progress

        public event EventHandler<string>? TitleChanged;
        public event EventHandler<string>? UrlChanged;
        public event EventHandler<bool>?   LoadingChanged;
        public event EventHandler?         NavStateChanged;
        public event EventHandler?         NewTabRequested;

        // CanGoBack/CanGoForward now check OUR stack, not just WebView2
        public bool CanGoBack    => _navIndex > 0;
        public bool CanGoForward => _navIndex < _navStack.Count - 1;

        public string? PeekBackUrl()    => CanGoBack    ? _navStack[_navIndex - 1] : null;
        public string? PeekForwardUrl() => CanGoForward ? _navStack[_navIndex + 1] : null;

        public BrowserTabContent()
        {
            InitializeComponent();
            Loaded += async (_, __) => await InitWebViewAsync();
        }

        // Shared environment — all tabs use same instance
        private static Microsoft.Web.WebView2.Core.CoreWebView2Environment? _sharedEnv;

        public static void ResetEnvironment() { /* no-op - cannot reset shared env */ }

        public static async Task<Microsoft.Web.WebView2.Core.CoreWebView2Environment> GetOrCreateEnvironmentAsync()
        {
            if (_sharedEnv != null) return _sharedEnv;
            // No force-dark flags - CSS injection handles dark mode safely
            _sharedEnv = await CoreWebView2Environment.CreateAsync(null, AppPaths.WebView2DataDir);
            return _sharedEnv;
        }

        private async Task InitWebViewAsync()
        {
            try
            {
                var env = await GetOrCreateEnvironmentAsync();
                await WebView.EnsureCoreWebView2Async(env);
                _webViewReady = true;
                WireUpEvents();
                ApplyColorScheme();
                if (!string.IsNullOrEmpty(_pendingUrl))
                    NavigateTo(_pendingUrl);
            }
            catch (Exception ex)
            {
                ShowErrorPage("WebView2 failed to start: " + ex.Message);
            }
        }

        private void WireUpEvents()
        {
            var wv = WebView.CoreWebView2;

            wv.NavigationStarting   += OnNavigationStarting;
            wv.NavigationCompleted  += OnNavigationCompleted;
            wv.DocumentTitleChanged += OnDocumentTitleChanged;
            wv.FaviconChanged       += OnFaviconChanged;
            wv.NewWindowRequested   += OnNewWindowRequested;
            wv.DownloadStarting     += OnDownloadStarting;
            wv.ContextMenuRequested += OnContextMenuRequested;

            // Close popups when user clicks into web content
            WebView.GotFocus += (_, __) =>
            {
                if (System.Windows.Application.Current.MainWindow is UI.MainWindow mw)
                    mw.CloseAllPopups();
            };

            // HistoryChanged fires on WebView2 background thread.
            // BeginInvoke is the ONLY safe option - never blocks, never deadlocks.
            // We no longer use WebView2's CanGoBack/Forward so this just triggers a UI refresh.
            wv.HistoryChanged += (_, __) =>
                Dispatcher.BeginInvoke(new Action(() => NavStateChanged?.Invoke(this, EventArgs.Empty)));

            wv.Settings.AreDefaultScriptDialogsEnabled   = true;
            wv.Settings.IsScriptEnabled                  = true;
            wv.Settings.AreDefaultContextMenusEnabled    = true;
            wv.Settings.AreBrowserAcceleratorKeysEnabled = true;

            // Apply dark/light mode to web content
            ApplyColorScheme();

            if (Settings.SettingsManager.Instance.Settings.BlockPopups)
                wv.NewWindowRequested += BlockPopupHandler;
        }

        private string? _darkModeScriptId;

        private const string DarkModeOnScript = @"
(function(){
    var s=document.getElementById('_gd');
    if(!s){s=document.createElement('style');s.id='_gd';document.documentElement.appendChild(s);}
    s.textContent='html{filter:invert(1) hue-rotate(180deg)!important}img,video,canvas,picture,svg,iframe{filter:invert(1) hue-rotate(180deg)!important}';
})();";

        private const string DarkModeOffScript = @"
(function(){var s=document.getElementById('_gd');if(s)s.parentNode.removeChild(s);})();";

        public async void ApplyColorScheme()
        {
            try
            {
                if (WebView.CoreWebView2 == null) return;

                var isDark = Settings.SettingsManager.Instance.Settings.IsDarkMode;

                WebView.CoreWebView2.Profile.PreferredColorScheme = isDark
                    ? Microsoft.Web.WebView2.Core.CoreWebView2PreferredColorScheme.Dark
                    : Microsoft.Web.WebView2.Core.CoreWebView2PreferredColorScheme.Light;

                // Always remove old registered script first
                if (_darkModeScriptId != null)
                {
                    WebView.CoreWebView2.RemoveScriptToExecuteOnDocumentCreated(_darkModeScriptId);
                    _darkModeScriptId = null;
                }

                if (isDark)
                {
                    // Register script for all future documents
                    _darkModeScriptId = await WebView.CoreWebView2
                        .AddScriptToExecuteOnDocumentCreatedAsync(DarkModeOnScript);
                    // Apply to current page now
                    await WebView.CoreWebView2.ExecuteScriptAsync(DarkModeOnScript);
                }
                else
                {
                    // Remove dark CSS then reload — only if showing a real web page
                    await WebView.CoreWebView2.ExecuteScriptAsync(DarkModeOffScript);
                    var url = WebView.CoreWebView2.Source;
                    if (!string.IsNullOrEmpty(url) &&
                        !url.StartsWith("about:") &&
                        WebView.Visibility == System.Windows.Visibility.Visible)
                    {
                        WebView.CoreWebView2.Reload();
                    }
                }
            }
            catch { }
        }

        private void ReapplyColorScheme() { }

        private void BlockPopupHandler(object? s, CoreWebView2NewWindowRequestedEventArgs e)
        { e.Handled = true; NavigateTo(e.Uri); }

        // ── Unified stack push ────────────────────────────────────────
        // Called every time a NEW navigation happens (not back/forward).
        private void PushToStack(string url)
        {
            if (_navSuppressAdd) return;
            // Trim any forward history when the user navigates to a new page
            if (_navIndex < _navStack.Count - 1)
                _navStack.RemoveRange(_navIndex + 1, _navStack.Count - _navIndex - 1);
            // Avoid duplicating the current entry
            if (_navStack.Count == 0 || _navStack[_navIndex] != url)
            {
                _navStack.Add(url);
                _navIndex = _navStack.Count - 1;
            }
        }

        private void OnNavigationStarting(object? s, CoreWebView2NavigationStartingEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                StartLoadAnimation();
                LoadingChanged?.Invoke(this, true);
                UrlChanged?.Invoke(this, e.Uri);
                if (Tab != null) { Tab.IsLoading = true; Tab.Url = e.Uri; }

                // Update title immediately with domain so taskbar shows new site right away
                try
                {
                    var uri    = new Uri(e.Uri);
                    var domain = uri.Host.Replace("www.", "");
                    var label  = string.IsNullOrEmpty(domain) ? "Loading..." : domain;
                    TitleChanged?.Invoke(this, label);
                    if (Tab != null) Tab.Title = label;
                }
                catch
                {
                    TitleChanged?.Invoke(this, "Loading...");
                }
            });
        }

        private void OnNavigationCompleted(object? s, CoreWebView2NavigationCompletedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                StopLoadAnimation();
                LoadingChanged?.Invoke(this, false);
                if (Tab != null) Tab.IsLoading = false;

                var url   = WebView.Source?.ToString() ?? string.Empty;
                var title = WebView.CoreWebView2?.DocumentTitle ?? string.Empty;

                if (Tab != null && !string.IsNullOrEmpty(url)) Tab.Url = url;
                if (Tab != null && !string.IsNullOrEmpty(title)) Tab.Title = title;

                // Always fire both so MainWindow updates address bar AND taskbar title
                UrlChanged?.Invoke(this, url);
                TitleChanged?.Invoke(this, title);

                // Push to our unified stack (suppressed during back/forward)
                if (!string.IsNullOrEmpty(url) && !url.StartsWith("about:"))
                    PushToStack(url);

                // Reset suppress flag AFTER PushToStack so back/forward don't corrupt stack
                _navSuppressAdd = false;

                NavStateChanged?.Invoke(this, EventArgs.Empty);

                if (!string.IsNullOrEmpty(url) && !url.StartsWith("about:"))
                    HistoryManager.Instance.AddVisit(url, title);

                if (!e.IsSuccess && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
                    ShowWebErrorOverlay(e.WebErrorStatus.ToString());

                // Re-apply dark mode CSS after each page load
                ReapplyColorScheme();
            });
        }

        private void OnDocumentTitleChanged(object? s, object e)
        {
            Dispatcher.Invoke(() =>
            {
                var title = WebView.CoreWebView2?.DocumentTitle ?? string.Empty;
                TitleChanged?.Invoke(this, title);
                if (Tab != null) Tab.Title = title;
            });
        }

        private void OnDownloadStarting(object? s, CoreWebView2DownloadStartingEventArgs e)
        {
            var op       = e.DownloadOperation;
            var fileName = Path.GetFileName(op.ResultFilePath);
            var folder   = Settings.SettingsManager.Instance.Settings.DownloadFolder;
            if (string.IsNullOrEmpty(folder)) folder = AppPaths.DefaultDownloadFolder;
            Directory.CreateDirectory(folder);
            var savePath     = Path.Combine(folder, fileName);
            e.ResultFilePath = savePath;
            e.Handled        = true;

            var item      = DownloadManager.Instance.CreateDownload(op.Uri, fileName);
            item.SavePath = savePath;

            // Notify MainWindow to show popup
            if (Application.Current.MainWindow is UI.MainWindow mw)
                mw.OnDownloadStarted();

            op.BytesReceivedChanged += (_, __) =>
            {
                item.BytesReceived = op.BytesReceived;
                item.TotalBytes    = (long)(op.TotalBytesToReceive ?? 0);
            };

            op.StateChanged += (_, __) =>
            {
                switch (op.State)
                {
                    case CoreWebView2DownloadState.Completed:
                        DownloadManager.Instance.CompleteDownload(item.Id);
                        if (Application.Current.MainWindow is UI.MainWindow mw2)
                            mw2.OnAllDownloadsComplete();
                        break;
                    case CoreWebView2DownloadState.Interrupted:
                        DownloadManager.Instance.FailDownload(item.Id);
                        if (Application.Current.MainWindow is UI.MainWindow mw3)
                            mw3.OnAllDownloadsComplete();
                        break;
                }
            };
        }

        private async void OnFaviconChanged(object? s, object e)
        {
            try
            {
                if (Tab == null) return;
                var stream = await WebView.CoreWebView2
                    .GetFaviconAsync(CoreWebView2FaviconImageFormat.Png)
                    .ConfigureAwait(false);
                if (stream == null) return;
                byte[] bytes;
                using (stream)
                {
                    using var buf = new MemoryStream();
                    await stream.CopyToAsync(buf).ConfigureAwait(false);
                    bytes = buf.ToArray();
                }
                if (bytes.Length == 0) return;
                await Dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        var bmp = new System.Windows.Media.Imaging.BitmapImage();
                        bmp.BeginInit();
                        bmp.StreamSource     = new MemoryStream(bytes);
                        bmp.CacheOption      = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                        bmp.DecodePixelWidth = 16;
                        bmp.EndInit();
                        bmp.Freeze();
                        if (Tab != null) Tab.Favicon = bmp;
                    }
                    catch { }
                });
            }
            catch { }
        }

        private void OnContextMenuRequested(object? s, CoreWebView2ContextMenuRequestedEventArgs e)
        {
            try
            {
                var deferral = e.GetDeferral();
                // LinkUri throws if target is not a link — read safely
                string linkUrl = string.Empty;
                try { linkUrl = e.ContextMenuTarget.LinkUri ?? string.Empty; } catch { }
                var hasLink = !string.IsNullOrEmpty(linkUrl);
                var pageUrl = WebView.CoreWebView2?.Source ?? string.Empty;

                // Remove built-in new window / incognito items
                var toRemove = new System.Collections.Generic.List<CoreWebView2ContextMenuItem>();
                foreach (var item in e.MenuItems)
                {
                    if (item.Name == "openLinkInNewWindow"          ||
                        item.Name == "openLinkInNewInprivateWindow"  ||
                        item.Name == "openInNewWindow"               ||
                        item.Name == "openInNewInprivateWindow")
                        toRemove.Add(item);
                }
                foreach (var item in toRemove)
                    e.MenuItems.Remove(item);

                if (hasLink)
                {
                    // ── Link context menu ──────────────────────────
                    var capturedUrl = linkUrl;

                    var newTabItem = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "Open link in new tab", null, CoreWebView2ContextMenuItemKind.Command);
                    newTabItem.CustomItemSelected += (_, __) =>
                        Dispatcher.BeginInvoke(new Action(() =>
                            NewTabRequested?.Invoke(capturedUrl, EventArgs.Empty)));
                    e.MenuItems.Insert(0, newTabItem);

                    var newWinItem = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "Open link in new window", null, CoreWebView2ContextMenuItemKind.Command);
                    newWinItem.CustomItemSelected += (_, __) =>
                        Dispatcher.BeginInvoke(new Action(() =>
                            NewTabRequested?.Invoke(capturedUrl, EventArgs.Empty)));
                    e.MenuItems.Insert(1, newWinItem);

                    var sep1 = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "", null, CoreWebView2ContextMenuItemKind.Separator);
                    e.MenuItems.Insert(2, sep1);
                }
                else
                {
                    // ── Page context menu (no link) ────────────────
                    // Remove items one by one (Clear() can throw COM exception)
                    while (e.MenuItems.Count > 0)
                        try { e.MenuItems.RemoveAt(0); } catch { break; }

                    // Back
                    var backItem = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "Back", null, CoreWebView2ContextMenuItemKind.Command);
                    backItem.CustomItemSelected += (_, __) =>
                        Dispatcher.BeginInvoke(new Action(() => WebView.CoreWebView2?.GoBack()));
                    e.MenuItems.Add(backItem);

                    // Forward
                    var fwdItem = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "Forward", null, CoreWebView2ContextMenuItemKind.Command);
                    fwdItem.CustomItemSelected += (_, __) =>
                        Dispatcher.BeginInvoke(new Action(() => WebView.CoreWebView2?.GoForward()));
                    e.MenuItems.Add(fwdItem);

                    // Reload
                    var reloadItem = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "Reload", null, CoreWebView2ContextMenuItemKind.Command);
                    reloadItem.CustomItemSelected += (_, __) =>
                        Dispatcher.BeginInvoke(new Action(() => WebView.CoreWebView2?.Reload()));
                    e.MenuItems.Add(reloadItem);

                    var sep2 = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "", null, CoreWebView2ContextMenuItemKind.Separator);
                    e.MenuItems.Add(sep2);

                    // Save page as
                    var saveItem = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "Save page as...", null, CoreWebView2ContextMenuItemKind.Command);
                    saveItem.CustomItemSelected += (_, __) =>
                        Dispatcher.BeginInvoke(new Action(async () =>
                        {
                            try { await WebView.CoreWebView2.ExecuteScriptAsync("window.print()"); }
                            catch { }
                        }));
                    e.MenuItems.Add(saveItem);

                    // Open page in new tab
                    var capturedPage = pageUrl;
                    var newTabPage = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "Open page in new tab", null, CoreWebView2ContextMenuItemKind.Command);
                    newTabPage.CustomItemSelected += (_, __) =>
                        Dispatcher.BeginInvoke(new Action(() =>
                            NewTabRequested?.Invoke(capturedPage, EventArgs.Empty)));
                    e.MenuItems.Add(newTabPage);

                    var sep3 = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "", null, CoreWebView2ContextMenuItemKind.Separator);
                    e.MenuItems.Add(sep3);

                    // Developer tools
                    var devItem = WebView.CoreWebView2.Environment.CreateContextMenuItem(
                        "Inspect element", null, CoreWebView2ContextMenuItemKind.Command);
                    devItem.CustomItemSelected += (_, __) =>
                        Dispatcher.BeginInvoke(new Action(() =>
                            WebView.CoreWebView2?.OpenDevToolsWindow()));
                    e.MenuItems.Add(devItem);
                }

                deferral.Complete();
            }
            catch { }
        }

        private void OnNewWindowRequested(object? s, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
            Dispatcher.Invoke(() => NewTabRequested?.Invoke(e.Uri, EventArgs.Empty));
        }

        // ── Public navigation API ─────────────────────────────────────

        public void NavigateTo(string url)
        {
            if (!_webViewReady) { _pendingUrl = url; return; }
            if (UrlHelper.IsInternalPage(url)) { ShowInternalPage(url); return; }
            try
            {
                WebView.Visibility       = Visibility.Visible;
                InternalFrame.Visibility = Visibility.Collapsed;
                ErrorOverlay.Visibility  = Visibility.Collapsed;
                WebView.CoreWebView2!.Navigate(url);
                // PushToStack happens in OnNavigationCompleted once the URL is confirmed
            }
            catch (Exception ex) { ShowErrorPage(ex.Message); }
        }

        public void GoBack()
        {
            if (!CanGoBack) return;
            _navSuppressAdd = true;
            _navIndex--;
            var url = _navStack[_navIndex];

            // Immediately update title for internal pages
            if (UrlHelper.IsInternalPage(url))
            {
                var title = url switch
                {
                    var u when u.StartsWith("internal://newtab")     => "New Tab",
                    var u when u.StartsWith("internal://update")      => "Update Gomium",
                    var u when u.StartsWith("internal://memory")      => "Memory Manager",
                    var u when u.StartsWith("internal://getstarted") => "Get Started",
                    var u when u.StartsWith("internal://update")      => "Update Gomium",
                    var u when u.StartsWith("internal://memory")      => "Memory Manager",
                    var u when u.StartsWith("internal://history")    => "History",
                    var u when u.StartsWith("internal://bookmarks")  => "Bookmarks",
                    var u when u.StartsWith("internal://downloads")  => "Downloads",
                    var u when u.StartsWith("internal://settings")   => "Settings",
                    _ => "Gomium"
                };
                TitleChanged?.Invoke(this, title);
                UrlChanged?.Invoke(this, url);
            }

            ExecuteNavTo(url);
            NavStateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void GoForward()
        {
            if (!CanGoForward) return;
            _navSuppressAdd = true;
            _navIndex++;
            var url = _navStack[_navIndex];

            // Immediately update title for internal pages
            if (UrlHelper.IsInternalPage(url))
            {
                var title = url switch
                {
                    var u when u.StartsWith("internal://newtab")     => "New Tab",
                    var u when u.StartsWith("internal://update")      => "Update Gomium",
                    var u when u.StartsWith("internal://memory")      => "Memory Manager",
                    var u when u.StartsWith("internal://getstarted") => "Get Started",
                    var u when u.StartsWith("internal://update")      => "Update Gomium",
                    var u when u.StartsWith("internal://memory")      => "Memory Manager",
                    var u when u.StartsWith("internal://history")    => "History",
                    var u when u.StartsWith("internal://bookmarks")  => "Bookmarks",
                    var u when u.StartsWith("internal://downloads")  => "Downloads",
                    var u when u.StartsWith("internal://settings")   => "Settings",
                    _ => "Gomium"
                };
                TitleChanged?.Invoke(this, title);
                UrlChanged?.Invoke(this, url);
            }

            ExecuteNavTo(url);
            NavStateChanged?.Invoke(this, EventArgs.Empty);
        }

        // Navigates WITHOUT pushing to stack (used by GoBack/GoForward)
        private void ExecuteNavTo(string url)
        {
            if (UrlHelper.IsInternalPage(url))
            {
                // Internal page — show it, suppress flag reset happens here
                _navSuppressAdd = false;
                ShowInternalPage(url);
                return;
            }
            if (!_webViewReady || WebView.CoreWebView2 == null) return;

            WebView.Visibility       = Visibility.Visible;
            InternalFrame.Visibility = Visibility.Collapsed;
            ErrorOverlay.Visibility  = Visibility.Collapsed;

            // Use WebView2 native back/forward — preserves page scroll, form state etc.
            // Only fall back to Navigate() if not in WebView2 history
            var wv = WebView.CoreWebView2;
            if (wv.CanGoBack && wv.Source != url)
            {
                // Try native back first
                wv.GoBack();
            }
            else if (wv.CanGoForward && wv.Source != url)
            {
                wv.GoForward();
            }
            else
            {
                // Not in native history — navigate fresh
                wv.Navigate(url);
            }
        }

        public void Reload()
        {
            var url = Tab?.Url ?? string.Empty;
            if (UrlHelper.IsInternalPage(url))
                NavigateTo(url);  // re-navigate internal page
            else
                WebView.CoreWebView2?.Reload();
        }
        public async System.Threading.Tasks.Task<System.Windows.Media.Imaging.BitmapSource?> CapturePreviewAsync()
        {
            try
            {
                if (WebView.CoreWebView2 == null || WebView.Visibility != Visibility.Visible)
                    return null;

                // Use WebView2 CapturePreview
                using var ms = new System.IO.MemoryStream();
                await WebView.CoreWebView2.CapturePreviewAsync(
                    Microsoft.Web.WebView2.Core.CoreWebView2CapturePreviewImageFormat.Png, ms);
                ms.Position = 0;

                var bmp = new System.Windows.Media.Imaging.BitmapImage();
                bmp.BeginInit();
                bmp.StreamSource   = ms;
                bmp.CacheOption    = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = 240;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch { return null; }
        }

        public void StopLoad()    => WebView.CoreWebView2?.Stop();

        public async void ExecuteFind(string text, bool backwards)
        {
            try
            {
                if (WebView.CoreWebView2 == null) return;
                if (string.IsNullOrEmpty(text))
                {
                    await WebView.CoreWebView2.ExecuteScriptAsync(
                        "window.find && window.getSelection().removeAllRanges();");
                    return;
                }
                // Use WebView2 built-in find
                await WebView.CoreWebView2.ExecuteScriptAsync(
                    $"window.find({System.Text.Json.JsonSerializer.Serialize(text)}, false, {(backwards ? "true" : "false")}, true, false, false, false);");
            }
            catch { }
        }
        public void SetTab(BrowserTab tab) => Tab = tab;
        public void OpenDevTools() => WebView.CoreWebView2?.OpenDevToolsWindow();
        private double _currentZoom = 1.0;

        public void SetZoom(double factor)
        {
            _currentZoom = Math.Max(0.25, Math.Min(5.0, factor));
            try
            {
                if (WebView.CoreWebView2 != null)
                    WebView.ZoomFactor = _currentZoom;
            }
            catch { }
            // Scale internal pages (NewTab, History etc.)
            var scale = new System.Windows.Media.ScaleTransform(_currentZoom, _currentZoom);
            InternalFrame.LayoutTransform = scale;
        }

        public double GetZoom() => _currentZoom;

        private void ShowInternalPage(string url)
        {
            WebView.Visibility       = Visibility.Collapsed;
            InternalFrame.Visibility = Visibility.Visible;
            Page page = url switch
            {
                var u when u.StartsWith("internal://newtab")     => new Pages.NewTabPage(),
                var u when u.StartsWith("internal://update")      => new Pages.UpdatePage(),
                var u when u.StartsWith("internal://memory")      => new Pages.MemoryPage(),
                var u when u.StartsWith("internal://getstarted") => new Pages.GetStartedPage(),
                var u when u.StartsWith("internal://bookmarks")  => new Pages.BookmarksPage(),
                var u when u.StartsWith("internal://history")    => new Pages.HistoryPage(),
                var u when u.StartsWith("internal://downloads")  => new Pages.DownloadsPage(),
                var u when u.StartsWith("internal://settings")   => new Pages.SettingsPage(),
                var u when u.StartsWith("internal://extensions") => new Pages.ExtensionsPage(),
                _ => new Pages.ErrorPage("Unknown page: " + url)
            };
            InternalFrame.Navigate(page);

            // For NewTab page, force keyboard focus to search box after frame loads
            if (page is Pages.NewTabPage ntp)
            {
                System.Windows.Navigation.LoadCompletedEventHandler? handler = null;
                handler = (_, __) =>
                {
                    InternalFrame.LoadCompleted -= handler; // unsubscribe immediately
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        var sb = ntp.FindName("SearchBox") as System.Windows.Controls.TextBox;
                        if (sb != null)
                        {
                            sb.Focus();
                            System.Windows.Input.Keyboard.Focus(sb);
                        }
                    }), System.Windows.Threading.DispatcherPriority.Input);
                };
                InternalFrame.LoadCompleted += handler;
            }
            if (Tab != null)
            {
                Tab.IsLoading = false;
                Tab.Url       = url;
                Tab.Favicon   = null;
                Tab.Title     = url switch
                {
                    var u when u.StartsWith("internal://newtab")     => "New Tab",
                    var u when u.StartsWith("internal://update")      => "Update Gomium",
                    var u when u.StartsWith("internal://memory")      => "Memory Manager",
                    var u when u.StartsWith("internal://getstarted") => "Get Started",
                    var u when u.StartsWith("internal://settings")   => "Settings",
                    var u when u.StartsWith("internal://history")    => "History",
                    var u when u.StartsWith("internal://bookmarks")  => "Bookmarks",
                    var u when u.StartsWith("internal://downloads")  => "Downloads",
                    var u when u.StartsWith("internal://extensions") => "Extensions",
                    _ => "New Tab"
                };
            }
            UrlChanged?.Invoke(this, url);   // tells MainWindow to clear the address bar

            // Push internal page to our unified stack
            PushToStack(url);
            NavStateChanged?.Invoke(this, EventArgs.Empty);
        }

        private void ShowErrorPage(string msg)
        {
            WebView.Visibility       = Visibility.Collapsed;
            InternalFrame.Visibility = Visibility.Visible;
            InternalFrame.Navigate(new Pages.ErrorPage(msg));
        }

        private void ShowWebErrorOverlay(string s) =>
            ShowErrorPage("Can't reach this page\n\n" + s);
        // ── Load bar animation ────────────────────────────────────────
        private System.Windows.Threading.DispatcherTimer? _loadTimer;
        private double _loadProgress;
        private System.Windows.Media.Animation.Storyboard? _shimmerSb;

        private void StartLoadAnimation()
        {
            StopLoadAnimation();
            _loadProgress = 0;
            LoadBarContainer.Visibility = Visibility.Visible;
            LoadBarFill.Width = 0;

            // Grow bar from 0 to ~85% during load
            var anim = new System.Windows.Media.Animation.DoubleAnimation
            {
                From = 0,
                To   = LoadBarContainer.ActualWidth * 0.85,
                Duration = new Duration(TimeSpan.FromSeconds(8)),
                EasingFunction = new System.Windows.Media.Animation.CubicEase
                    { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut }
            };
            LoadBarFill.BeginAnimation(System.Windows.FrameworkElement.WidthProperty, anim);

            // Shimmer loop
            var shimmerAnim = new System.Windows.Media.Animation.DoubleAnimation
            {
                From           = -60,
                To             = LoadBarContainer.ActualWidth + 60,
                Duration       = new Duration(TimeSpan.FromSeconds(1.2)),
                RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever
            };
            ShimmerTransform.BeginAnimation(
                System.Windows.Media.TranslateTransform.XProperty, shimmerAnim);
        }

        private void StopLoadAnimation()
        {
            ShimmerTransform.BeginAnimation(
                System.Windows.Media.TranslateTransform.XProperty, null);

            // Snap to full width then fade out
            LoadBarFill.BeginAnimation(System.Windows.FrameworkElement.WidthProperty, null);
            if (LoadBarContainer.Visibility != Visibility.Visible) return;

            LoadBarFill.Width = LoadBarContainer.ActualWidth;
            var fadeOut = new System.Windows.Media.Animation.DoubleAnimation
            {
                From     = 1, To = 0,
                Duration = new Duration(TimeSpan.FromMilliseconds(250)),
                BeginTime = TimeSpan.FromMilliseconds(150)
            };
            fadeOut.Completed += (_, __) =>
            {
                LoadBarContainer.Visibility = Visibility.Collapsed;
                LoadBarContainer.Opacity    = 1;
            };
            LoadBarContainer.BeginAnimation(UIElement.OpacityProperty, fadeOut);
        }

        // ── Page fade-in ──────────────────────────────────────────────
        private static void FadeIn(UIElement el)
        {
            el.Opacity = 0;
            var anim = new System.Windows.Media.Animation.DoubleAnimation
            {
                From     = 0, To = 1,
                Duration = new Duration(TimeSpan.FromMilliseconds(180)),
                EasingFunction = new System.Windows.Media.Animation.QuadraticEase
                    { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut }
            };
            el.BeginAnimation(UIElement.OpacityProperty, anim);
        }

    }
}