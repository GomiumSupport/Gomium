using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GomiumBrowser.Bookmarks;
using GomiumBrowser.Models;
using GomiumBrowser.Settings;
using GomiumBrowser.Tabs;
using GomiumBrowser.UI.Controls;
using GomiumBrowser.UI.Dialogs;
using GomiumBrowser.Utilities;

namespace GomiumBrowser.UI
{
    public partial class MainWindow : Window
    {
        private readonly ObservableCollection<BrowserTab> _tabs = new();
        private BrowserTab?   _activeTab;
        private OmniboxPopup? _omnibox;

        

        public MainWindow()
        {
            InitializeComponent();
            Loaded += (_, __) =>
            {
                _omnibox = new OmniboxPopup(OmniboxBorder);
                _omnibox.Committed += (_, url) => NavigateCurrentTab(url);
            };
            // Close dropdown when user switches to ANOTHER app (not our own popups)
            Deactivated += (_, __) =>
            {
                // Ignore if one of our own popups just opened (they steal focus temporarily)
                if (HamburgerPopup.IsOpen || ThemePopup.IsOpen || DownloadPopup.IsOpen) return;
                _omnibox?.Close();
                try { AddressBar.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)); }
                catch { }
            };
            RefreshBookmarksBar();
            // First run -> show Get Started page, otherwise open normal new tab
            var cfg = SettingsManager.Instance.Settings;
            var startUrl = App._startupUrl;
            if (!string.IsNullOrEmpty(startUrl))
                OpenNewTab(startUrl);
            else if (cfg.IsFirstRun)
            {
                cfg.IsFirstRun = false;
                SettingsManager.Instance.Save();
                OpenNewTab("internal://getstarted");
            }
            else
                OpenNewTab(cfg.NewTabPage);
            RefreshProfile();
            StartRamMonitor();
            // Apply saved theme on startup
            Utilities.ThemeManager.ApplyFromSettings();
            UpdateThemeCards();

            // Start update checker
            UpdateSystem.UpdateManager.Instance.UpdateAvailable      += OnUpdateAvailable;
            UpdateSystem.UpdateManager.Instance.CriticalUpdateRequired += OnCriticalUpdate;
            UpdateSystem.UpdateManager.Instance.StartAutoCheck();

            // Show default browser prompt immediately after window shows
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (Dialogs.DefaultBrowserDialog.ShouldShow())
                    new Dialogs.DefaultBrowserDialog { Owner = this }.ShowDialog();
            }), System.Windows.Threading.DispatcherPriority.Loaded, null);
        }

        private void OnUpdateAvailable(object? s, UpdateSystem.UpdateInfo info)
        {
            UpdateBanner.Visibility  = Visibility.Visible;
            BannerGrad1.Color = System.Windows.Media.Color.FromRgb(0x15, 0x57, 0xB0);
            BannerGrad2.Color = System.Windows.Media.Color.FromRgb(0x1A, 0x73, 0xE8);
            UpdateBannerIcon.Text    = "\uE777"; // shield
            UpdateBannerTitle.Text   = $"Update available — Gomium {info.Version}";
            UpdateBannerText.Text    = "New features and improvements are ready to install.";
            // Show ! badge on hamburger
            if (HamUpdateBadge != null) HamUpdateBadge.Visibility = Visibility.Visible;
            // Update badge in ham menu
            if (UpdateBadge != null)   UpdateBadge.Visibility = Visibility.Visible;
        }

        private void OnCriticalUpdate(object? s, UpdateSystem.UpdateInfo info)
        {
            UpdateBanner.Visibility  = Visibility.Visible;
            BannerGrad1.Color = System.Windows.Media.Color.FromRgb(0xC6, 0x28, 0x28);
            BannerGrad2.Color = System.Windows.Media.Color.FromRgb(0xEA, 0x43, 0x35);
            UpdateBannerIcon.Text    = "\uEA39"; // warning
            UpdateBannerTitle.Text   = $"⚠ Update required — Gomium {info.Version}";
            UpdateBannerText.Text    = "Your browser may stop working correctly without this update.";
            if (HamUpdateBadge != null) HamUpdateBadge.Visibility = Visibility.Visible;
            if (UpdateBadge != null)    UpdateBadge.Visibility = Visibility.Visible;

            // Modal for critical
            Dispatcher.BeginInvoke(() =>
            {
                var r = MessageBox.Show(
                    $"Critical update available (v{info.Version}).\n\n" +
                    "Your browser may not display some websites correctly without this update.\n\n" +
                    "Update now?",
                    "Update Required", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (r == MessageBoxResult.Yes) OpenOrUpdateNow(info);
            });
        }

        private void UpdateBanner_Click(object s, RoutedEventArgs e)
            => OpenOrActivate("internal://update");

        private void UpdateBanner_MouseUp(object s, System.Windows.Input.MouseButtonEventArgs e)
            => OpenOrActivate("internal://update");

        private void UpdateBannerDismiss_Click(object s, RoutedEventArgs e)
        {
            UpdateBanner.Visibility = Visibility.Collapsed;
            // Keep ! badge on hamburger so user knows there's still an update
        }

        // ── Theme float button ────────────────────────────────────────
        private void ThemeFloatBtn_Click(object s, RoutedEventArgs e)
        {
            UpdateThemeCards();
            ThemePopup.IsOpen = !ThemePopup.IsOpen;
        }

        private void LightMode_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            var cfg = SettingsManager.Instance.Settings;
            cfg.IsDarkMode = false;
            SettingsManager.Instance.Save();
            Utilities.ThemeManager.Apply(false, cfg.AccentColor ?? "#FF1A73E8");
            RedrawTabs();
            UpdateThemeCards();
        }

        private void DarkMode_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            var cfg = SettingsManager.Instance.Settings;
            cfg.IsDarkMode = true;
            SettingsManager.Instance.Save();
            Utilities.ThemeManager.Apply(true, cfg.AccentColor ?? "#FF1A73E8");
            RedrawTabs();
            UpdateThemeCards();
        }

        private void AccentColor_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (s is System.Windows.Controls.Border b && b.Tag is string hex)
            {
                var cfg = SettingsManager.Instance.Settings;
                cfg.AccentColor = hex;
                SettingsManager.Instance.Save();
                Utilities.ThemeManager.Apply(cfg.IsDarkMode, hex);
                RedrawTabs();
                UpdateThemeCards();
            }
        }

        private void BgImage_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!(s is System.Windows.Controls.Border b)) return;
            var tag = b.Tag as string ?? "none";
            string bgValue = tag;

            if (tag == "custom")
            {
                var dlg = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.webp|All files|*.*",
                    Title  = "Choose background image"
                };
                if (dlg.ShowDialog() != true) return;
                bgValue = "file:" + dlg.FileName;
            }

            var cfg = SettingsManager.Instance.Settings;
            cfg.NewTabBackground = bgValue;
            SettingsManager.Instance.Save();

            // Reload all open NewTab pages
            foreach (var tab in _tabs)
            {
                if (tab.Url?.StartsWith("internal://newtab") == true)
                    tab.Content?.NavigateTo("internal://newtab");
            }
        }

        private void RedrawTabs()
        {
            foreach (var child in TabStrip.Children.OfType<UI.Controls.TabItemControl>())
                child.RefreshTheme();

            // Reset shared WebView2 environment so new tabs pick up dark/light flags
            UI.Controls.BrowserTabContent.ResetEnvironment();

            // Apply to all existing tabs
            foreach (var tab in _tabs)
                tab.Content?.ApplyColorScheme();
        }

        private void UpdateThemeCards()
        {
            var isDark = SettingsManager.Instance.Settings.IsDarkMode;
            var accent = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(
                    SettingsManager.Instance.Settings.AccentColor ?? "#FF1A73E8"));
            LightModeCard.BorderBrush = isDark ? System.Windows.Media.Brushes.Transparent : accent;
            DarkModeCard.BorderBrush  = isDark ? accent : System.Windows.Media.Brushes.Transparent;
        }

        // ════════════════════════════ TABS ════════════════════════════

        private BrowserTab OpenNewTab(string url = "internal://newtab")
        {
            var tab = new BrowserTab { Url = url };
            _tabs.Add(tab);

            var header = new TabItemControl();
            header.SetTab(tab);
            header.TabSelected       += (_, __) => ActivateTab(tab);
            header.TabCloseRequested += (_, __) => CloseTab(tab);

            // Tab preview on hover
            header.MouseEnter += (_, e) => ShowTabPreview(header, tab);
            header.MouseLeave += (_, e) => HideTabPreview();

            // Drag & drop
            header.MouseMove += (_, e) =>
            {
                if (e.LeftButton == MouseButtonState.Pressed && header.IsMouseOver)
                {
                    HideTabPreview();
                    DragDrop.DoDragDrop(header, tab, DragDropEffects.Move);
                }
            };
            header.Drop += (_, e) =>
            {
                if (e.Data.GetData(typeof(BrowserTab)) is BrowserTab draggedTab
                    && draggedTab != tab)
                    MoveTab(draggedTab, tab);
            };
            header.AllowDrop = true;

            // Animate tab opening: scale from 0.7 to 1.0 + fade in
            header.Opacity = 0;
            header.RenderTransformOrigin = new System.Windows.Point(0.5, 1.0);
            header.RenderTransform = new System.Windows.Media.ScaleTransform(0.85, 0.85);
            TabStrip.Children.Add(header);

            header.Loaded += (_, __) =>
            {
                var fadeIn = new System.Windows.Media.Animation.DoubleAnimation
                    { From = 0, To = 1, Duration = TimeSpan.FromMilliseconds(150) };
                var scaleX = new System.Windows.Media.Animation.DoubleAnimation
                    { From = 0.85, To = 1, Duration = TimeSpan.FromMilliseconds(180),
                      EasingFunction = new System.Windows.Media.Animation.CubicEase
                        { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut } };
                var scaleY = scaleX.Clone();
                header.BeginAnimation(UIElement.OpacityProperty, fadeIn);
                if (header.RenderTransform is System.Windows.Media.ScaleTransform st)
                {
                    st.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty, scaleX);
                    st.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty, scaleY);
                }
            };

            var content = new BrowserTabContent();
            content.SetTab(tab);

            content.TitleChanged   += (_, t)  => { if (_activeTab == tab) UpdateTitle(t); };
            content.UrlChanged     += (_, u)  => { if (_activeTab == tab) UpdateAddressBar(u); };
            content.LoadingChanged += (_, __)  => { if (_activeTab == tab) UpdateSpinner(); };
            content.NavStateChanged += (_, __) => { UpdateNavButtons(); };
            content.NewTabRequested += (s, _) =>
            {
                if (s is string newUrl) OpenNewTab(newUrl);
                else OpenNewTab();
            };

            tab.Content = content;
            ContentArea.Children.Add(content);
            ActivateTab(tab);
            content.NavigateTo(url);
            return tab;
        }

        private void ActivateTab(BrowserTab tab)
        {
            if (_activeTab != null) _activeTab.IsSelected = false;
            foreach (UIElement el in ContentArea.Children)
                el.Visibility = Visibility.Collapsed;

            _activeTab     = tab;
            tab.IsSelected = true;

            if (tab.Content != null)
            {
                tab.Content.Visibility = Visibility.Visible;
                // Fade in the new tab content
                tab.Content.Opacity = 0;
                tab.Content.BeginAnimation(UIElement.OpacityProperty,
                    new System.Windows.Media.Animation.DoubleAnimation
                    {
                        From = 0, To = 1,
                        Duration = TimeSpan.FromMilliseconds(120),
                        EasingFunction = new System.Windows.Media.Animation.QuadraticEase
                            { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut }
                    });

                UpdateAddressBar(tab.Url);
                UpdateNavButtons();
                UpdateSpinner();
                UpdateTitle(tab.Title);
                // Sync zoom label with this tab's actual zoom
                try
                {
                    _zoomLevel = (int)Math.Round(tab.Content.GetZoom() * 100);
                    if (ZoomLabel != null) ZoomLabel.Text = _zoomLevel + "%";
                    if (ZoomIndicator != null)
                    {
                        ZoomIndicator.Visibility = _zoomLevel != 100
                            ? Visibility.Visible : Visibility.Collapsed;
                        if (ZoomIndicatorLabel != null)
                            ZoomIndicatorLabel.Text = _zoomLevel + "%";
                    }
                }
                catch { _zoomLevel = 100; }
            }
        }

        private void CloseTab(BrowserTab tab)
        {
            if (_tabs.Count == 1) { tab.Content?.NavigateTo("internal://newtab"); return; }
            int idx = _tabs.IndexOf(tab);
            if (tab.Content != null) ContentArea.Children.Remove(tab.Content);
            TabStrip.Children.OfType<TabItemControl>()
                .FirstOrDefault(c => c.BrowserTab == tab)
                ?.let(h => TabStrip.Children.Remove(h));
            _tabs.Remove(tab);
            if (_activeTab == tab)
                ActivateTab(_tabs[Math.Min(idx, _tabs.Count - 1)]);
        }

        // ════════════════════════ NAVIGATION ═════════════════════════

        public void NavigateCurrentTab(string url)
        {
            _omnibox?.Close();
            if (_activeTab?.Content == null) return;
            var parsed = UrlHelper.ParseInput(url, SettingsManager.Instance.Settings.SearchEngineUrl);
            _activeTab.Content.NavigateTo(parsed);
            UpdateAddressBar(parsed);
            Keyboard.ClearFocus();
            ContentArea.Focus();
        }

        private void CommitAddressBar()
        {
            var raw = AddressBar.Text.Trim();
            if (!string.IsNullOrEmpty(raw)) NavigateCurrentTab(raw);
        }

        // ════════════════════════ UI STATE ═══════════════════════════

        private void UpdateNavButtons()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(UpdateNavButtons));
                return;
            }
            bool canBack    = _activeTab?.Content?.CanGoBack    ?? false;
            bool canForward = _activeTab?.Content?.CanGoForward ?? false;
            BackBtn.IsEnabled = canBack;
            FwdBtn.IsEnabled  = canForward;
            // Sync taskbar thumb buttons
            try
            {
                ThumbBack.IsEnabled    = canBack;
                ThumbForward.IsEnabled = canForward;
            }
            catch { }
        }

        // Taskbar thumbnail button handlers
        private void Thumb_Back(object s, EventArgs e)    => _activeTab?.Content?.GoBack();
        private void Thumb_Forward(object s, EventArgs e) => _activeTab?.Content?.GoForward();
        private void Thumb_NewTab(object s, EventArgs e)  => OpenNewTab();


        private void UpdateSpinner()
        {
            bool loading = _activeTab?.IsLoading ?? false;
            RefreshIcon.Text       = loading ? "\uE711" : "\uE72C";
            RefreshStopBtn.ToolTip = loading ? "Stop (Esc)" : "Reload page (F5)";
        }

        private void UpdateAddressBar(string url)
        {
            if (AddressBar.IsFocused) return;

            // Show placeholder and clear bar for ALL internal pages and empty URLs
            bool isInternal2 = string.IsNullOrEmpty(url) || UrlHelper.IsInternalPage(url);
            OmniboxPlaceholder.Visibility = isInternal2 ? Visibility.Visible : Visibility.Collapsed;
            AddressBar.Text = isInternal2 ? string.Empty : UrlHelper.ForDisplay(url);

            bool secure = url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            bool isInternal = UrlHelper.IsInternalPage(url);

            LockIcon.Text = isInternal ? "\uE946" : (secure ? "\uE72E" : "\uE946");
            LockIcon.Foreground = secure && !isInternal
                ? new SolidColorBrush(Color.FromRgb(0x18, 0x80, 0x38))
                : new SolidColorBrush(Color.FromRgb(0x5F, 0x63, 0x68));

            bool bookmarked = !isInternal && BookmarkManager.Instance.IsBookmarked(url);
            if (BookmarkStarBtn.Template?.FindName("StarIcon", BookmarkStarBtn) is TextBlock star)
            {
                star.Text       = bookmarked ? "\uE735" : "\uE734";
                star.Foreground = bookmarked
                    ? new SolidColorBrush(Color.FromRgb(0xFB, 0xBC, 0x05))
                    : new SolidColorBrush(Color.FromRgb(0x5F, 0x63, 0x68));
            }
        }

        private void UpdateTitle(string title)
        {
            var pageTitle = string.IsNullOrWhiteSpace(title) ? "New Tab" : title;
            Title = $"{pageTitle} - Gomium Browser";
            if (TaskbarInfo != null)
                TaskbarInfo.Description = pageTitle; // Shows in taskbar tooltip/thumbnail
            UpdateTaskbar();
        }

        private void UpdateTaskbar()
        {
            try
            {
                if (TaskbarInfo == null) return;

                // Show current page title in taskbar tooltip
                TaskbarInfo.Description = Title;

                // Update back/forward thumb buttons
                var canBack    = _activeTab?.Content?.CanGoBack    ?? false;
                var canForward = _activeTab?.Content?.CanGoForward ?? false;
                if (ThumbBack    != null) ThumbBack.IsEnabled    = canBack;
                if (ThumbForward != null) ThumbForward.IsEnabled  = canForward;

                // Overlay icon: show tab count badge
                UpdateTabCountOverlay();

                // Update JumpList with open tabs
                UpdateJumpList();
            }
            catch { }
        }

        private void UpdateTabCountOverlay()
        {
            try
            {
                int count = _tabs?.Count ?? 0;
                if (count <= 1) { TaskbarInfo.Overlay = null; return; }

                // Draw a small circle with tab count
                const int size = 20;
                var dv = new System.Windows.Media.DrawingVisual();
                using (var dc = dv.RenderOpen())
                {
                    // Blue circle
                    dc.DrawEllipse(
                        (System.Windows.Media.Brush)Resources["AccentColorBrush"],
                        null,
                        new System.Windows.Point(size / 2.0, size / 2.0),
                        size / 2.0, size / 2.0);

                    // Count text
                    var text = new System.Windows.Media.FormattedText(
                        count > 9 ? "9+" : count.ToString(),
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Windows.FlowDirection.LeftToRight,
                        new System.Windows.Media.Typeface("Segoe UI"),
                        count > 9 ? 8 : 11,
                        System.Windows.Media.Brushes.White,
                        96);
                    dc.DrawText(text, new System.Windows.Point(
                        size / 2.0 - text.Width / 2,
                        size / 2.0 - text.Height / 2));
                }

                var rtb = new System.Windows.Media.Imaging.RenderTargetBitmap(
                    size, size, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                rtb.Render(dv);
                rtb.Freeze();
                TaskbarInfo.Overlay = rtb;
            }
            catch { TaskbarInfo.Overlay = null; }
        }

        private void UpdateJumpList()
        {
            try
            {
                var jumpList = new System.Windows.Shell.JumpList();
                jumpList.ShowRecentCategory  = false;
                jumpList.ShowFrequentCategory = false;

                foreach (var tab in _tabs.Take(10))
                {
                    if (string.IsNullOrEmpty(tab.Url) ||
                        tab.Url.StartsWith("internal://")) continue;

                    var task = new System.Windows.Shell.JumpTask
                    {
                        Title            = string.IsNullOrEmpty(tab.Title) ? tab.Url : tab.Title,
                        Description      = tab.Url,
                        ApplicationPath  = System.Reflection.Assembly.GetExecutingAssembly().Location,
                        Arguments        = $"--url \"{tab.Url}\"",
                        CustomCategory   = "Open Tabs"
                    };
                    jumpList.JumpItems.Add(task);
                }

                // Add fixed tasks
                jumpList.JumpItems.Add(new System.Windows.Shell.JumpTask
                {
                    Title           = "New Tab",
                    Description     = "Open a new tab",
                    ApplicationPath = System.Reflection.Assembly.GetExecutingAssembly().Location,
                    Arguments       = "--new-tab",
                    CustomCategory  = "Actions"
                });

                System.Windows.Shell.JumpList.SetJumpList(Application.Current, jumpList);
                jumpList.Apply();
            }
            catch { }
        }

        private void ThumbBack_Click(object s, EventArgs e)
        {
            if (_activeTab?.Content == null) return;
            _activeTab.Content.GoBack();
            if (_activeTab.Content.PeekBackUrl() is string url) UpdateAddressBar(url);
        }
        private void ThumbForward_Click(object s, EventArgs e)
        {
            if (_activeTab?.Content == null) return;
            _activeTab.Content.GoForward();
            if (_activeTab.Content.PeekForwardUrl() is string url) UpdateAddressBar(url);
        }
        private void ThumbNewTab_Click(object s, EventArgs e)
            => OpenNewTab();

        public void RefreshProfile()
        {
            var p = ProfileManager.Current;
            ProfileInitial.Text = p.AvatarLetter;
            try
            {
                if (ColorConverter.ConvertFromString(p.AvatarColor) is Color c)
                {
                    var brush = new SolidColorBrush(c);
                    ProfileCircle.Background = brush;
                    // Update sidebar avatar too
                    if (SidebarAvatarText?.Parent is Border sideCircle)
                        sideCircle.Background = brush;
                }
            }
            catch { }
            // Update sidebar avatar text
            try { if (SidebarAvatarText != null) SidebarAvatarText.Text = p.AvatarLetter; }
            catch { }
        }

        /// <summary>If a history page is currently open in any tab, navigate it to reload with fresh data.</summary>
        public void ReloadHistoryIfOpen()
        {
            foreach (var tab in _tabs)
            {
                if (tab.Url != null &&
                    (tab.Url.StartsWith("internal://history") ||
                     tab.Url.StartsWith("internal://newtab")))
                {
                    tab.Content?.NavigateTo(tab.Url);
                }
            }
        }

        /// <summary>Call this after switching profiles — reloads all data-dependent UI.</summary>
        public void OpenNewTabPublic(string url) => OpenNewTab(url);
        public int TabCount => _tabs.Count;

        public void OpenProfileFromGetStarted()
        {
            var pt = ProfileBtn.PointToScreen(new Point(ProfileBtn.ActualWidth, ProfileBtn.ActualHeight));
            _profileDialog = new UI.Dialogs.ProfileDialog(Utilities.ProfileManager.Current, pt) { Owner = this };
            _profileDialog.Closed += (_, __) => _profileDialog = null;
            _profileDialog.Show();
        }

        public void OpenThemeFromGetStarted()
        {
            UpdateThemeCards();
            ThemePopup.IsOpen = true;
        }

        public void RefreshAfterProfileSwitch()
        {
            RefreshProfile();
            RefreshBookmarksBar();

            // Reload any open internal pages that show profile data
            foreach (var tab in _tabs)
            {
                if (tab.Url != null && (
                    tab.Url.StartsWith("internal://history") ||
                    tab.Url.StartsWith("internal://newtab") ||
                    tab.Url.StartsWith("internal://bookmarks")))
                {
                    tab.Content?.NavigateTo(tab.Url);
                }
            }
        }

        // ════════════════════════ BOOKMARKS BAR ══════════════════════

        public void RefreshBookmarksBar()
        {
            BookmarksBar.Children.Clear();
            var s = SettingsManager.Instance.Settings;
            BookmarksBarBorder.Visibility = s.ShowBookmarksBar ? Visibility.Visible : Visibility.Collapsed;
            var items = BookmarkManager.Instance.GetByFolder("Bookmarks Bar").ToList();
            BookmarksEmptyLabel.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (var bm in items)
            {
                var btn = MakeBookmarkButton(bm.Title, bm.Url);
                btn.Click += (_, __) => NavigateCurrentTab(bm.Url);
                BookmarksBar.Children.Add(btn);
            }
        }

        private static Button MakeBookmarkButton(string title, string url)
        {
            // --- layout ---
            var sp = new StackPanel { Orientation = Orientation.Horizontal };

            // Favicon image — starts as globe, loads async
            var faviconImg = new Image
            {
                Width = 16, Height = 16,
                Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 5, 0),
                Source = MakeGlobeIcon()   // placeholder until real favicon arrives
            };
            RenderOptions.SetBitmapScalingMode(faviconImg, BitmapScalingMode.HighQuality);

            // Kick off async favicon download
            _ = LoadFaviconAsync(url, faviconImg);

            var lbl = new TextBlock
            {
                Text = title.Length > 22 ? title[..22] + "…" : title,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(0x20, 0x21, 0x24)),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 140
            };

            sp.Children.Add(faviconImg);
            sp.Children.Add(lbl);

            var bg = new Border
            {
                Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 3, 6, 3),
                Child = sp,
                Cursor = Cursors.Hand
            };

            var btn = new Button
            {
                Template = new ControlTemplate(typeof(Button)),   // will be overridden below
                Margin = new Thickness(1, 0, 1, 0),
                ToolTip = url,
                Cursor = Cursors.Hand
            };

            // Build minimal template that just shows the Border
            var t   = new ControlTemplate(typeof(Button));
            var vt  = new FrameworkElementFactory(typeof(ContentPresenter));
            t.VisualTree = vt;
            btn.Template = t;
            btn.Content  = bg;

            // Hover / press colours
            bg.MouseEnter += (_, __) => bg.Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xEA, 0xED));
            bg.MouseLeave += (_, __) => bg.Background = Brushes.Transparent;

            return btn;
        }

        private static DrawingImage MakeGlobeIcon()
        {
            // Simple grey globe glyph as placeholder
            var geo = Geometry.Parse("M8,0 C3.6,0 0,3.6 0,8 0,12.4 3.6,16 8,16 12.4,16 16,12.4 16,8 16,3.6 12.4,0 8,0Z");
            var dg  = new DrawingGroup();
            dg.Children.Add(new GeometryDrawing(
                new SolidColorBrush(Color.FromRgb(0xBD, 0xC1, 0xC6)),
                null, geo));
            return new DrawingImage(dg);
        }

        private static async System.Threading.Tasks.Task LoadFaviconAsync(string url, Image img)
        {
            try
            {
                var host = new Uri(url.StartsWith("http") ? url : "https://" + url).Host;
                var faviconUrl = $"https://www.google.com/s2/favicons?domain={host}&sz=32";

                using var http   = new System.Net.Http.HttpClient();
                http.Timeout     = TimeSpan.FromSeconds(5);
                var bytes        = await http.GetByteArrayAsync(faviconUrl);

                // Build BitmapImage on UI thread from downloaded bytes
                await img.Dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        using var ms = new System.IO.MemoryStream(bytes);
                        var bmp = new System.Windows.Media.Imaging.BitmapImage();
                        bmp.BeginInit();
                        bmp.StreamSource      = ms;
                        bmp.DecodePixelWidth  = 32;
                        bmp.CacheOption       = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                        bmp.EndInit();
                        bmp.Freeze();
                        img.Source = bmp;
                    }
                    catch { /* keep globe fallback */ }
                });
            }
            catch { /* network error — keep globe fallback */ }
        }

        private static ControlTemplate BuildBookmarkTemplate(string title, string url)
        {
            // Legacy — no longer called, kept to avoid compile error
            var t = new ControlTemplate(typeof(Button));
            return t;
        }

        // ════════════════════════ OMNIBOX ════════════════════════════

        private System.Windows.Media.Brush GetBrush(string key, System.Windows.Media.Color fallback)
        {
            try { return (System.Windows.Media.Brush)Resources[key]; }
            catch { return new SolidColorBrush(fallback); }
        }

        private void AddressBar_GotFocus(object s, RoutedEventArgs e)
        {
            OmniboxPlaceholder.Visibility = Visibility.Collapsed;
            AddressBar.SelectAll();
            OmniboxBorder.Background  = GetBrush("OmniboxFocusBrush", Colors.White);
            OmniboxBorder.BorderBrush = GetBrush("AccentColorBrush",  Color.FromRgb(0x1A, 0x73, 0xE8));
            try
            {
                var accentBrush = GetBrush("AccentColorBrush", Color.FromRgb(0x1A, 0x73, 0xE8));
                var accentColor = accentBrush is SolidColorBrush scb ? scb.Color : Color.FromRgb(0x1A, 0x73, 0xE8);
                OmniboxBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect
                    { ShadowDepth = 0, BlurRadius = 6, Color = accentColor, Opacity = 0.22 };
            }
            catch { OmniboxBorder.Effect = null; }
            var url = _activeTab?.Url ?? string.Empty;
            AddressBar.Text = UrlHelper.IsInternalPage(url) ? string.Empty : url;
            AddressBar.SelectAll();
        }

        private void AddressBar_LostFocus(object s, RoutedEventArgs e)
        {
            OmniboxBorder.Background  = GetBrush("OmniboxBgBrush",     Color.FromRgb(0xF1, 0xF3, 0xF4));
            OmniboxBorder.BorderBrush = GetBrush("OmniboxBorderBrush", Color.FromRgb(0xE0, 0xE0, 0xE0));
            OmniboxBorder.Effect      = null;
            Dispatcher.InvokeAsync(() => _omnibox?.Close(),
                System.Windows.Threading.DispatcherPriority.Background);
            UpdateAddressBar(_activeTab?.Url ?? string.Empty);
        }

        private void AddressBar_TextChanged(object s, TextChangedEventArgs e)
        {
            if (AddressBar.IsFocused && !string.IsNullOrEmpty(AddressBar.Text))
                _omnibox?.Update(AddressBar.Text);
            else
                _omnibox?.Close();
        }

        private void AddressBar_PreviewKeyDown(object s, KeyEventArgs e)
        {
            if (_omnibox?.HandleKey(e.Key) == true) e.Handled = true;
        }

        private void AddressBar_KeyDown(object s, KeyEventArgs e)
        {
            if (e.Handled) return;
            if (e.Key == Key.Enter)  { CommitAddressBar(); e.Handled = true; }
            if (e.Key == Key.Escape) { _omnibox?.Close(); CloseAllPopups(); ContentArea.Focus(); e.Handled = true; }
        }

        // ════════════════════════ HANDLERS ═══════════════════════════

        private void NewTab_Click(object s, RoutedEventArgs e)  => OpenNewTab();

        // ════════════════ SIDEBAR ════════════════
        private void SidebarHome_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
            => NavigateCurrentTab("internal://newtab");
        private void SideNewTab_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
            => OpenNewTab();
        private void SideHistory_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
            => OpenOrActivate("internal://history");
        private void SideBookmarks_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
            => OpenOrActivate("internal://bookmarks");
        private void SideDownloads_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
            => OpenOrActivate("internal://downloads");
        private void SideSettings_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
            => OpenOrActivate("internal://settings");
        private void SideProfile_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
            => Profile_Click(ProfileBtn, new RoutedEventArgs());

        private void SideRam_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
            => OpenOrActivate("internal://memory");

        private void OpenOrUpdateNow(UpdateSystem.UpdateInfo info)
            => OpenOrActivate("internal://update");

        // RAM monitoring
        private System.Windows.Threading.DispatcherTimer? _ramTimer;

        private void StartRamMonitor()
        {
            _ramTimer = new System.Windows.Threading.DispatcherTimer
                { Interval = TimeSpan.FromSeconds(2) };
            _ramTimer.Tick += (_, __) => UpdateRamWidget();
            _ramTimer.Start();
            UpdateRamWidget();
        }

        private void UpdateRamWidget()
        {
            try
            {
                var proc   = System.Diagnostics.Process.GetCurrentProcess();
                var mb     = proc.WorkingSet64 / 1024 / 1024;
                var label  = mb >= 1024 ? $"{mb / 1024.0:F1}GB" : $"{mb}MB";
                if (SideRamLabel != null) SideRamLabel.Text = label;

                // Color: green < 500MB, yellow < 1GB, red >= 1GB
                var color = mb < 500
                    ? System.Windows.Media.Color.FromRgb(0x34, 0xA8, 0x53)
                    : mb < 1024
                        ? System.Windows.Media.Color.FromRgb(0xFB, 0xBC, 0x05)
                        : System.Windows.Media.Color.FromRgb(0xEA, 0x43, 0x35);

                if (SideRamBar != null)
                {
                    SideRamBar.Background = new SolidColorBrush(color);
                    // Scale bar: 28px = 2GB max
                    var width = Math.Min(28, mb / 2000.0 * 28);
                    SideRamBar.Width = Math.Max(2, width);
                }

                if (SideRamLabel != null)
                    SideRamLabel.Foreground = new SolidColorBrush(color);
            }
            catch { }
        }
        private void Back_Click(object s, RoutedEventArgs e)
        {
            if (_activeTab?.Content == null) return;
            _activeTab.Content.GoBack();
            // Immediately update address bar with the URL we're going back to
            if (_activeTab.Content.PeekBackUrl() is string url)
                UpdateAddressBar(url);
        }

        private void Forward_Click(object s, RoutedEventArgs e)
        {
            if (_activeTab?.Content == null) return;
            _activeTab.Content.GoForward();
            if (_activeTab.Content.PeekForwardUrl() is string url)
                UpdateAddressBar(url);
        }

        // ════════════════ TAB PREVIEW ════════════════
        private System.Windows.Threading.DispatcherTimer? _previewTimer;

        private void ShowTabPreview(TabItemControl header, BrowserTab tab)
        {
            _previewTimer?.Stop();
            _previewTimer = new System.Windows.Threading.DispatcherTimer
                { Interval = TimeSpan.FromMilliseconds(500) };
            _previewTimer.Tick += async (_, __) =>
            {
                _previewTimer.Stop();
                if (!header.IsMouseOver) return;

                TabPreviewTitle.Text = string.IsNullOrEmpty(tab.Title) ? "New Tab" : tab.Title;
                TabPreviewUrl.Text   = UrlHelper.IsInternalPage(tab.Url ?? "") ? "" : tab.Url ?? "";
                TabPreviewPopup.PlacementTarget = header;

                // Capture thumbnail
                if (tab.Content != null && !UrlHelper.IsInternalPage(tab.Url ?? ""))
                {
                    try
                    {
                        var bmp = await tab.Content.CapturePreviewAsync();
                        if (bmp != null) TabPreviewImage.Source = bmp;
                        TabPreviewImage.Visibility = Visibility.Visible;
                    }
                    catch { TabPreviewImage.Visibility = Visibility.Collapsed; }
                }
                else
                {
                    TabPreviewImage.Visibility = Visibility.Collapsed;
                }

                TabPreviewPopup.IsOpen = true;
            };
            _previewTimer.Start();
        }

        private void HideTabPreview()
        {
            _previewTimer?.Stop();
            TabPreviewPopup.IsOpen = false;
        }

        // ════════════════ DRAG & DROP TABS ════════════════
        private void MoveTab(BrowserTab draggedTab, BrowserTab targetTab)
        {
            var fromIdx = _tabs.IndexOf(draggedTab);
            var toIdx   = _tabs.IndexOf(targetTab);
            if (fromIdx < 0 || toIdx < 0 || fromIdx == toIdx) return;

            // Move in data list
            _tabs.RemoveAt(fromIdx);
            _tabs.Insert(toIdx, draggedTab);

            // Move tab header in UI
            var fromHeader = TabStrip.Children.OfType<TabItemControl>()
                .FirstOrDefault(c => c.BrowserTab == draggedTab);
            var toHeader = TabStrip.Children.OfType<TabItemControl>()
                .FirstOrDefault(c => c.BrowserTab == targetTab);

            if (fromHeader == null || toHeader == null) return;

            TabStrip.Children.Remove(fromHeader);
            var newIdx = TabStrip.Children.IndexOf(toHeader);
            TabStrip.Children.Insert(newIdx, fromHeader);
        }
        private void OpenFindBar()
        {
            FindBar.Visibility = Visibility.Visible;
            FindBox.Focus();
            FindBox.SelectAll();
        }

        private void FindBox_TextChanged(object s, System.Windows.Controls.TextChangedEventArgs e)
        {
            ExecuteFind(FindBox.Text, false);
        }

        private void FindBox_KeyDown(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Return && e.KeyboardDevice.Modifiers == ModifierKeys.Shift)
                ExecuteFind(FindBox.Text, true);  // previous
            else if (e.Key == Key.Return)
                ExecuteFind(FindBox.Text, false); // next
            else if (e.Key == Key.Escape)
                CloseFindBar();
        }

        private void FindNext_Click(object s, RoutedEventArgs e)
            => ExecuteFind(FindBox.Text, false);
        private void FindPrev_Click(object s, RoutedEventArgs e)
            => ExecuteFind(FindBox.Text, true);

        private void FindClose_Click(object s, RoutedEventArgs e)
            => CloseFindBar();

        private void CloseFindBar()
        {
            FindBar.Visibility = Visibility.Collapsed;
            // Clear highlights
            _activeTab?.Content?.ExecuteFind("", false);
            ContentArea.Focus();
        }

        private void ExecuteFind(string query, bool backwards)
        {
            if (_activeTab?.Content == null) return;
            if (string.IsNullOrEmpty(query))
            {
                FindResultLabel.Text = "";
                _activeTab.Content.ExecuteFind("", false);
                return;
            }
            _activeTab.Content.ExecuteFind(query, backwards);
        }

        private void RefreshStop_Click(object s, RoutedEventArgs e)
        {
            if (_activeTab?.IsLoading == true)
            {
                _activeTab.Content?.StopLoad();
            }
            else
            {
                var url = _activeTab?.Url ?? string.Empty;
                // If on internal page, re-navigate to it (not WebView reload)
                if (UrlHelper.IsInternalPage(url))
                    _activeTab?.Content?.NavigateTo(url);
                else
                    _activeTab?.Content?.Reload();
            }
        }

        private void BookmarkStar_Click(object s, RoutedEventArgs e)
        {
            var url = _activeTab?.Url ?? string.Empty;
            if (string.IsNullOrEmpty(url) || UrlHelper.IsInternalPage(url)) return;
            if (BookmarkManager.Instance.IsBookmarked(url))
                BookmarkManager.Instance.RemoveByUrl(url);
            else
                BookmarkManager.Instance.Add(new BookmarkItem { Title = _activeTab?.Title ?? url, Url = url });
            UpdateAddressBar(url);
            RefreshBookmarksBar();
        }

        private ProfileDialog? _profileDialog;

        private void Profile_Click(object s, RoutedEventArgs e)
        {
            // If already open, close it
            if (_profileDialog != null && _profileDialog.IsVisible)
            {
                _profileDialog.Close();
                _profileDialog = null;
                return;
            }
            if (s is Button btn)
            {
                var pt = btn.PointToScreen(new Point(btn.ActualWidth, btn.ActualHeight));
                _profileDialog = new ProfileDialog(ProfileManager.Current, pt) { Owner = this };
                _profileDialog.Closed += (_, __) => _profileDialog = null;
                _profileDialog.Show();
            }
        }

        private void Extensions_Click(object s, RoutedEventArgs e)   => OpenOrActivate("internal://extensions");
        private void MenuBookmarks_Click(object s, RoutedEventArgs e) => OpenOrActivate("internal://bookmarks");
        private void MenuHistory_Click(object s, RoutedEventArgs e)   => OpenOrActivate("internal://history");
        private void MenuDownloads_Click(object s, RoutedEventArgs e) => OpenOrActivate("internal://downloads");
        private void MenuSettings_Click(object s, RoutedEventArgs e)  => OpenOrActivate("internal://settings");
        private void MenuDevTools_Click(object s, RoutedEventArgs e)  => _activeTab?.Content?.OpenDevTools();

        private void DownloadsBtn_Click(object s, RoutedEventArgs e)
        {
            var dl = Downloads.DownloadManager.Instance.Downloads;
            DownloadPopupList.ItemsSource  = dl;
            DownloadEmptyState.Visibility  = dl.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            DownloadPopup.IsOpen           = !DownloadPopup.IsOpen;
        }

        private void DownloadSeeAll_Click(object s, RoutedEventArgs e)
        {
            DownloadPopup.IsOpen = false;
            OpenOrActivate("internal://downloads");
        }

        private void PopupCancel_Click(object s, RoutedEventArgs e)
        {
            if (s is System.Windows.Controls.Button btn && btn.Tag is string id)
                Downloads.DownloadManager.Instance.CancelDownload(id);
        }

        public void OnDownloadStarted()
        {
            Dispatcher.Invoke(() =>
            {
                DownloadBadge.Visibility       = Visibility.Visible;
                var dl = Downloads.DownloadManager.Instance.Downloads;
                DownloadPopupList.ItemsSource  = dl;
                DownloadEmptyState.Visibility  = Visibility.Collapsed;
                DownloadPopup.IsOpen           = true;
            });
        }

        public void OnAllDownloadsComplete()
        {
            Dispatcher.Invoke(() =>
            {
                var active = Downloads.DownloadManager.Instance.Downloads
                    .Any(d => d.State == Models.DownloadState.InProgress);
                if (!active) DownloadBadge.Visibility = Visibility.Collapsed;
            });
        }

        private void HamburgerMenu_Click(object s, RoutedEventArgs e)
        {
            // Refresh profile info
            var p = ProfileManager.Current;
            HamMenuAvatar.Text  = p.AvatarLetter;
            HamMenuName.Text    = p.Name;
            HamMenuStatus.Text  = p.IsSignedIn ? p.Email : "Not signed in";
            try
            {
                if (ColorConverter.ConvertFromString(p.AvatarColor) is Color c)
                    ((Border)HamMenuAvatar.Parent).Background = new SolidColorBrush(c);
            }
            catch { }
            // Sync zoom with actual WebView zoom
            if (_activeTab?.Content != null)
            {
                try
                {
                    var z = (int)Math.Round(_activeTab.Content.GetZoom() * 100);
                    _zoomLevel = z;
                    ZoomLabel.Text = z + "%";
                }
                catch { ZoomLabel.Text = _zoomLevel + "%"; }
            }
            HamburgerPopup.IsOpen = !HamburgerPopup.IsOpen;
        }

        private void HamMenuProfile_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        { HamburgerPopup.IsOpen = false; Profile_Click(ProfileBtn, new RoutedEventArgs()); }

        private void HamNewTab_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        { HamburgerPopup.IsOpen = false; NewTab_Click(s, new RoutedEventArgs()); }

        private void HamHistory_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        { HamburgerPopup.IsOpen = false; OpenOrActivate("internal://history"); }

        private void HamDownloads_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        { HamburgerPopup.IsOpen = false; OpenOrActivate("internal://downloads"); }

        private void HamBookmarks_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        { HamburgerPopup.IsOpen = false; OpenOrActivate("internal://bookmarks"); }

        private void HamSettings_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        { HamburgerPopup.IsOpen = false; OpenOrActivate("internal://settings"); }

        private void HamExtensions_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        { HamburgerPopup.IsOpen = false; OpenOrActivate("internal://extensions"); }

        private void HamDevTools_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        { HamburgerPopup.IsOpen = false; _activeTab?.Content?.OpenDevTools(); }

        private void HamAbout_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        { HamburgerPopup.IsOpen = false; MenuAbout_Click(s, new RoutedEventArgs()); }

        private void HamUpdate_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            HamburgerPopup.IsOpen = false;
            OpenOrActivate("internal://update");
        }

        private int _zoomLevel = 100;
        private void ZoomIn_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            _zoomLevel = Math.Min(_zoomLevel + 10, 300);
            if (ZoomLabel != null) ZoomLabel.Text = _zoomLevel + "%";
            _activeTab?.Content?.SetZoom(_zoomLevel / 100.0);
        }
        private void ZoomOut_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            _zoomLevel = Math.Max(_zoomLevel - 10, 25);
            ZoomLabel.Text = _zoomLevel + "%";
            _activeTab?.Content?.SetZoom(_zoomLevel / 100.0);
        }

        private void MenuAbout_Click(object s, RoutedEventArgs e)
            => MessageBox.Show("Gomium Browser  v1.0.0\n\nBuilt with WPF + Microsoft WebView2 (Chromium)",
                "About Gomium", MessageBoxButton.OK, MessageBoxImage.Information);

        private void OpenOrActivate(string url)
        {
            var existing = _tabs.FirstOrDefault(t => t.Url.StartsWith(url, StringComparison.OrdinalIgnoreCase));
            if (existing != null) ActivateTab(existing);
            else OpenNewTab(url);
        }

        // ════════════════════════ KEYBOARD ═══════════════════════════

        private void Window_PreviewMouseDown(object s, MouseButtonEventArgs e)
        {
            // Close popups if click is outside them
            if (HamburgerPopup.IsOpen && !IsClickInsidePopup(HamburgerPopup, e))
                HamburgerPopup.IsOpen = false;
            if (ThemePopup.IsOpen && !IsClickInsidePopup(ThemePopup, e))
                ThemePopup.IsOpen = false;
            if (DownloadPopup.IsOpen && !IsClickInsidePopup(DownloadPopup, e))
                DownloadPopup.IsOpen = false;

            // Close ProfileDialog on click outside it
            if (_profileDialog != null && _profileDialog.IsVisible)
            {
                try
                {
                    var pos  = e.GetPosition(_profileDialog);
                    var size = new Size(_profileDialog.ActualWidth, _profileDialog.ActualHeight);
                    bool inside = pos.X >= 0 && pos.Y >= 0
                               && pos.X <= size.Width && pos.Y <= size.Height;
                    if (!inside) { _profileDialog.Close(); _profileDialog = null; }
                }
                catch { }
            }
        }

        private static bool IsClickInsidePopup(System.Windows.Controls.Primitives.Popup popup, MouseButtonEventArgs e)
        {
            if (popup.Child == null) return false;
            try
            {
                var pos = e.GetPosition(popup.Child);
                var size = popup.Child.RenderSize;
                return pos.X >= 0 && pos.Y >= 0 && pos.X <= size.Width && pos.Y <= size.Height;
            }
            catch { return true; } // assume inside on error to avoid closing accidentally
        }

        public void CloseAllPopups()
        {
            if (HamburgerPopup.IsOpen) HamburgerPopup.IsOpen = false;
            if (ThemePopup.IsOpen)     ThemePopup.IsOpen     = false;
            if (DownloadPopup.IsOpen)  DownloadPopup.IsOpen  = false;
        }

        private void Window_KeyDown(object s, KeyEventArgs e)
        {
            bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
            if (e.Key == Key.F12)         { MenuDevTools_Click(s, e); return; }
            if (e.Key == Key.F5 && !ctrl) { RefreshStop_Click(s, e);  return; }
            if (!ctrl) return;
            switch (e.Key)
            {
                case Key.T:        OpenNewTab(); break;
                case Key.W:        if (_activeTab != null) CloseTab(_activeTab); break;
                case Key.L:        Dispatcher.InvokeAsync(() => { AddressBar.Focus(); AddressBar.SelectAll(); }); break;
                case Key.D:        BookmarkStar_Click(this, e); break;
                case Key.H:        OpenOrActivate("internal://history"); break;
                case Key.J:        OpenOrActivate("internal://downloads"); break;
                case Key.R:        RefreshStop_Click(this, e); break;
                case Key.F:
                    OpenFindBar();
                    e.Handled = true;
                    break;
                case Key.OemComma: OpenOrActivate("internal://settings"); break;
                // Zoom shortcuts
                case Key.OemPlus:
                case Key.Add:
                    DoZoom(+10); e.Handled = true; break;
                case Key.OemMinus:
                case Key.Subtract:
                    DoZoom(-10); e.Handled = true; break;
                case Key.D0:
                case Key.NumPad0:
                    DoZoom(0); e.Handled = true; break; // reset to 100%
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.SystemKey == Key.Left  && e.KeyboardDevice.Modifiers == ModifierKeys.Alt)
                { Back_Click(this, e); e.Handled = true; }
            if (e.SystemKey == Key.Right && e.KeyboardDevice.Modifiers == ModifierKeys.Alt)
                { Forward_Click(this, e); e.Handled = true; }
        }

        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            base.OnPreviewMouseWheel(e);
            if (!Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) return;
            e.Handled = true;
            DoZoom(e.Delta > 0 ? +10 : -10);
        }

        private void DoZoom(int delta)
        {
            if (delta == 0)
                _zoomLevel = 100;
            else
                _zoomLevel = Math.Max(25, Math.Min(300, _zoomLevel + delta));

            if (ZoomLabel != null) ZoomLabel.Text = _zoomLevel + "%";
            _activeTab?.Content?.SetZoom(_zoomLevel / 100.0);

            // Show/hide zoom indicator in address bar
            if (ZoomIndicator != null)
            {
                ZoomIndicator.Visibility = _zoomLevel != 100
                    ? Visibility.Visible : Visibility.Collapsed;
                if (ZoomIndicatorLabel != null)
                    ZoomIndicatorLabel.Text = _zoomLevel + "%";
            }
        }

        private void ZoomIndicator_Click(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            DoZoom(0); // reset to 100%
        }

        // ════════════════════════ WINDOW CHROME ══════════════════════

        private void TitleBar_MouseDown(object s, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2) { MaxRestore_Click(s, e); return; }
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        private void Minimise_Click(object s, RoutedEventArgs e)  => WindowState = WindowState.Minimized;
        private void Close_Click(object s, RoutedEventArgs e)     => Close();

        private void MaxRestore_Click(object s, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            MaxRestoreIcon.Text   = WindowState == WindowState.Maximized ? "\uE923" : "\uE739";
            MaxRestoreBtn.ToolTip = WindowState == WindowState.Maximized ? "Restore down" : "Maximise";
        }
    }

    internal static class Ext
    {
        public static void let<T>(this T? obj, Action<T> a) where T : class { if (obj != null) a(obj); }
    }
}
