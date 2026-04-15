using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using GomiumBrowser.Bookmarks;
using GomiumBrowser.History;
using GomiumBrowser.Settings;
using GomiumBrowser.Utilities;

namespace GomiumBrowser.Pages
{
    public partial class NewTabPage : Page
    {
        // ── Suggestion popup ──────────────────────────────────────────
        private Popup?      _popup;
        private StackPanel? _popupList;
        private Border?     _popupContainer;
        private List<SugItem> _suggestions = new();
        private int           _hoveredIdx  = -1;

        private record SugItem(string Icon, string IconBg, string Title, string Sub, string Target, string? HistoryId = null);

        private static SolidColorBrush C_Hover => Res("ButtonHoverBrush",  0x3C, 0x40, 0x43);
        private static SolidColorBrush C_Text  => Res("ForegroundBrush",   0xE8, 0xEA, 0xED);
        private static SolidColorBrush C_Sub   => Res("SubtleFgBrush",     0x9A, 0xA0, 0xA6);
        private static SolidColorBrush C_Bg    => Res("OmniboxBgBrush", 0x3C, 0x40, 0x43);
        private static SolidColorBrush C_Border => Res("ChromeDividerBrush", 0x3C, 0x40, 0x43);

        private static SolidColorBrush Res(string key, byte r, byte g, byte b)
        {
            try { if (Application.Current?.Resources[key] is SolidColorBrush br) return br; }
            catch { }
            return new SolidColorBrush(Color.FromRgb(r, g, b));
        }
        private static readonly FontFamily      F_UI     = new("Segoe UI");
        private static readonly FontFamily      F_MDL2   = new("Segoe MDL2 Assets");

        public NewTabPage()
        {
            InitializeComponent();
            Loaded += (_, __) =>
            {
                BuildPopup();
                ApplyBackground();
                // Close dropdown if user switches to another window
                if (Application.Current.MainWindow is UI.MainWindow mw)
                    mw.Deactivated += (_, __) => ClosePopup();
            };
        }

        private void Page_Loaded(object s, System.Windows.RoutedEventArgs e)
        {
            ApplyBackground();
        }

        private void ApplyBackground()
        {
            try
            {
                var bg = Settings.SettingsManager.Instance.Settings.NewTabBackground ?? "none";
                BgImageElement.Visibility    = Visibility.Collapsed;
                BgGradientElement.Visibility = Visibility.Collapsed;
                if (bg == "none") return;

                if (bg.StartsWith("file:"))
                {
                    var path = bg.Substring(5);
                    if (System.IO.File.Exists(path))
                    {
                        BgImageElement.Source     = new System.Windows.Media.Imaging.BitmapImage(new Uri(path));
                        BgImageElement.Visibility = Visibility.Visible;
                    }
                }
                else if (bg.StartsWith("gradient"))
                {
                    var (c1, c2) = bg switch
                    {
                        "gradient1" => ("#FF1A73E8", "#FF9C27B0"),
                        "gradient2" => ("#FF43A047", "#FF00ACC1"),
                        "gradient3" => ("#FFFF6D00", "#FFE53935"),
                        "gradient4" => ("#FFEC407A", "#FFFFCA28"),
                        _           => ("#FF1A73E8", "#FF9C27B0")
                    };
                    var color1 = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(c1)!;
                    var color2 = (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(c2)!;
                    var brush = new System.Windows.Media.LinearGradientBrush(color1, color2,
                        new System.Windows.Point(0,0), new System.Windows.Point(1,1));
                    BgGradientElement.Fill       = brush;
                    BgGradientElement.Visibility = Visibility.Visible;
                }
            }
            catch { }
        }

        // ── Build the popup once the visual tree exists ───────────────
        private void BuildPopup()
        {
            _popupList = new StackPanel { Background = C_Bg };

            _popupContainer = new Border
            {
                Child           = _popupList,
                Background      = C_Bg,
                CornerRadius    = new CornerRadius(12),
                BorderBrush     = C_Border,
                BorderThickness = new Thickness(1),
                Effect          = new DropShadowEffect
                    { ShadowDepth = 0, BlurRadius = 24, Color = Colors.Black, Opacity = 0.16 }
            };

            _popup = new Popup
            {
                Child              = _popupContainer,
                PlacementTarget    = SearchBox,
                Placement          = PlacementMode.Bottom,
                StaysOpen          = true,
                AllowsTransparency = true,
                PopupAnimation     = PopupAnimation.None,
                VerticalOffset     = 4,
            };

            // Keep popup width in sync with the search box
            SearchBox.SizeChanged += (_, __) => SyncWidth();
            SyncWidth();

            SearchBox.Focus();
            System.Windows.Input.Keyboard.Focus(SearchBox);
        }

        private void SyncWidth()
        {
            if (_popupContainer == null) return;
            double w = SearchBox.ActualWidth;
            if (w > 0) { _popupContainer.MinWidth = w; _popupContainer.MaxWidth = w; }
        }

        // ── Events ────────────────────────────────────────────────────
        private void SearchBox_Loaded(object s, RoutedEventArgs e)
        {
            // Frame steals focus — must use Keyboard.Focus to get real keyboard input
            Dispatcher.BeginInvoke(new Action(() =>
            {
                SearchBox.Focus();
                System.Windows.Input.Keyboard.Focus(SearchBox);
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void SearchBox_TextChanged(object s, TextChangedEventArgs e)
        {
            bool hasText = !string.IsNullOrEmpty(SearchBox.Text);
            SearchPlaceholder.Visibility = hasText ? Visibility.Collapsed : Visibility.Visible;
            ClearSearchBtn.Visibility    = hasText ? Visibility.Visible   : Visibility.Collapsed;
            var q = SearchBox.Text;
            if (string.IsNullOrWhiteSpace(q)) { ClosePopup(); return; }
            UpdateSuggestions(q);
        }

        private void ClearSearch_Click(object s, RoutedEventArgs e)
        {
            SearchBox.Text = string.Empty;
            SearchBox.Focus();
            ClosePopup();
        }

        private void SearchBox_PreviewKeyDown(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                if (_hoveredIdx >= 0 && _hoveredIdx < _suggestions.Count)
                {
                    Navigate(_suggestions[_hoveredIdx].Target);
                    ClosePopup();
                }
                else
                {
                    Navigate(SearchBox.Text);
                    ClosePopup();
                }
                return;
            }

            if (_popup?.IsOpen != true) return;
            if (e.Key == Key.Down)
            {
                SetHover(Math.Min(_hoveredIdx + 1, _suggestions.Count - 1));
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                SetHover(Math.Max(_hoveredIdx - 1, 0));
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                ClosePopup();
                e.Handled = true;
            }
        }

        private void SearchBox_KeyDown(object s, KeyEventArgs e)
        {
            // Handled in PreviewKeyDown
        }

        private void SearchBox_LostFocus(object s, RoutedEventArgs e)
        {
            // Delay close so clicks on popup rows register first
            Dispatcher.BeginInvoke(new Action(ClosePopup),
                System.Windows.Threading.DispatcherPriority.Background);
        }

        // ── Suggestion logic ──────────────────────────────────────────
        private void UpdateSuggestions(string q)
        {
            _suggestions = BuildSuggestions(q);
            if (_suggestions.Count == 0) { ClosePopup(); return; }
            // Refresh theme each time popup opens
            if (_popupContainer != null)
            {
                _popupContainer.Background  = C_Bg;
                _popupContainer.BorderBrush = C_Border;
            }
            if (_popupList != null) _popupList.Background = C_Bg;
            RebuildPopup();
            SyncWidth();
            if (_popup != null) _popup.IsOpen = true;
        }

        private List<SugItem> BuildSuggestions(string q)
        {
            var result   = new List<SugItem>();
            var cfg      = SettingsManager.Instance.Settings;
            var searchUrl = cfg.SearchEngineUrl + Uri.EscapeDataString(q);
            var engine    = cfg.DefaultSearchEngine ?? "Google";

            // 1. Search
            result.Add(new SugItem("\uE721", "#FF1A73E8", q, $"Search {engine}", searchUrl));

            // 2. Direct URL
            var parsed = UrlHelper.ParseInput(q, cfg.SearchEngineUrl);
            if (parsed != searchUrl)
                result.Add(new SugItem("\uE774", "#FF34A853", parsed, "Go to website", parsed));

            // 3. History
            var ql = q.ToLowerInvariant();
            foreach (var h in HistoryManager.Instance.Search(ql).Take(5))
                result.Add(new SugItem("\uE81C", "#FF5F6368",
                    string.IsNullOrEmpty(h.Title) ? h.Url : h.Title,
                    h.Url, h.Url, h.Id));

            // 4. Bookmarks
            foreach (var b in BookmarkManager.Instance.GetAll()
                .Where(b => b.Title.ToLower().Contains(ql) || b.Url.ToLower().Contains(ql))
                .Take(3))
                result.Add(new SugItem("\uE734", "#FFFBBC05", b.Title, b.Url, b.Url));

            return result.Take(8).ToList();
        }

        private void RebuildPopup()
        {
            if (_popupList == null) return;
            _popupList.Children.Clear();
            _hoveredIdx = -1;

            _popupList.Children.Add(new Border { Height = 6 });

            for (int i = 0; i < _suggestions.Count; i++)
                _popupList.Children.Add(MakeRow(_suggestions[i], i));

            _popupList.Children.Add(new Border { Height = 6 });
        }

        private Border MakeRow(SugItem item, int idx)
        {
            var isSearch = idx == 0;

            // Colored icon circle
            SolidColorBrush iconBg;
            try { iconBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString(item.IconBg)); }
            catch { iconBg = new SolidColorBrush(Colors.Gray); }

            var iconCircle = new Border
            {
                Width = 34, Height = 34, CornerRadius = new CornerRadius(17),
                Background = iconBg, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = item.Icon, FontFamily = F_MDL2, FontSize = 14,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };

            var titleBlock = new TextBlock
            {
                Text = item.Title, FontFamily = F_UI, FontSize = 14,
                FontWeight = isSearch ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = C_Text, TextTrimming = TextTrimming.CharacterEllipsis
            };

            var subBlock = new TextBlock
            {
                Text = item.Sub, FontFamily = F_UI, FontSize = 11,
                Foreground = C_Sub, TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2, 0, 0)
            };

            var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textStack.Children.Add(titleBlock);
            textStack.Children.Add(subBlock);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Grid.SetColumn(iconCircle, 0);
            Grid.SetColumn(textStack, 1);
            grid.Children.Add(iconCircle);
            grid.Children.Add(textStack);

            // X button — only for history rows
            if (item.HistoryId != null)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(36) });

                var xBtn = new Border
                {
                    Width = 26, Height = 26, CornerRadius = new CornerRadius(13),
                    Background = Brushes.Transparent, Cursor = Cursors.Hand,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock
                    {
                        Text = "\uE711", FontFamily = F_MDL2, FontSize = 11,
                        Foreground = C_Sub,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Grid.SetColumn(xBtn, 2);
                grid.Children.Add(xBtn);

                xBtn.MouseEnter += (_, __) => xBtn.Background = C_Hover;
                xBtn.MouseLeave += (_, __) => xBtn.Background = Brushes.Transparent;
                xBtn.MouseLeftButtonUp += (_, e) =>
                {
                    e.Handled = true; // don't navigate
                    HistoryManager.Instance.Remove(item.HistoryId);
                    UpdateSuggestions(SearchBox.Text); // refresh list
                };
            }

            var row = new Border
            {
                Child = grid, Background = Brushes.Transparent,
                Padding = new Thickness(8, 8, 8, 8), Cursor = Cursors.Hand
            };

            row.MouseEnter        += (_, __) => SetHover(idx);
            row.MouseLeave        += (_, __) => { if (_hoveredIdx == idx) { _hoveredIdx = -1; row.Background = Brushes.Transparent; } };
            row.MouseLeftButtonUp += (_, __) => { Navigate(item.Target); ClosePopup(); };

            return row;
        }

        private void SetHover(int idx)
        {
            if (_popupList == null) return;
            // Clear all (skip first/last padding)
            for (int i = 1; i < _popupList.Children.Count - 1; i++)
                if (_popupList.Children[i] is Border b) b.Background = Brushes.Transparent;
            _hoveredIdx = idx;
            if (_popupList.Children[idx + 1] is Border hb) hb.Background = C_Hover;
        }

        private void ClosePopup()
        {
            if (_popup != null) _popup.IsOpen = false;
            _hoveredIdx = -1;
        }


        // ── Navigation ────────────────────────────────────────────────
        private void QuickAccess_Click(object s, RoutedEventArgs e)
        {
            if (s is Button btn && btn.Tag is string url)
                Navigate(url);
        }

        private void SearchBorder_Click(object s, MouseButtonEventArgs e)
        {
            SearchBox.Focus();
            System.Windows.Input.Keyboard.Focus(SearchBox);
        }

        private void Navigate(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return;
            var url = UrlHelper.ParseInput(input, SettingsManager.Instance.Settings.SearchEngineUrl);
            if (Application.Current.MainWindow is UI.MainWindow mw)
                mw.NavigateCurrentTab(url);
        }

        private void Tile_RightClick(object s, MouseButtonEventArgs e)
        {
            if (!(s is Button btn && btn.Tag is string url)) return;
            e.Handled = true;

            var menu = new ContextMenu();

            var openNewTab = new MenuItem { Header = "Open in new tab" };
            openNewTab.Click += (_, __) =>
            {
                if (Application.Current.MainWindow is UI.MainWindow mw)
                    mw.OpenNewTabPublic(url);
            };

            var openHere = new MenuItem { Header = "Open" };
            openHere.Click += (_, __) => Navigate(url);

            var remove = new MenuItem
            {
                Header     = "Remove shortcut",
                Foreground = new SolidColorBrush(Color.FromRgb(0xE5, 0x39, 0x35))
            };
            remove.Click += (_, __) =>
            {
                if (btn.Parent is Panel p) p.Children.Remove(btn);
            };

            menu.Items.Add(openNewTab);
            menu.Items.Add(openHere);
            menu.Items.Add(new Separator());
            menu.Items.Add(remove);
            menu.IsOpen = true;
            btn.ContextMenu = menu;
        }

    }
}