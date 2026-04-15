using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using GomiumBrowser.Bookmarks;
using GomiumBrowser.History;
using GomiumBrowser.Settings;
using GomiumBrowser.Utilities;

namespace GomiumBrowser.UI.Controls
{
    public class OmniboxPopup
    {
        private readonly Popup      _popup;
        private readonly Border     _container;
        private readonly StackPanel _list;
        private int                 _hovered = -1;
        private List<OmniItem>      _items   = new();

        public event EventHandler<string>? Committed;

        private record OmniItem(string Icon, string IconBg, string Title, string Sub, string Target, bool IsSearch, string? HistoryId = null);

        // Colors
        // Dynamic — reads from current theme resources
        private static SolidColorBrush C_Bg     => Res("OmniboxBgBrush",     0x3C, 0x40, 0x43);
        private static SolidColorBrush C_Hover  => Res("ButtonHoverBrush",   0x3C, 0x40, 0x43);
        private static SolidColorBrush C_Text   => Res("ForegroundBrush",    0xE8, 0xEA, 0xED);
        private static SolidColorBrush C_Sub    => Res("SubtleFgBrush",      0x9A, 0xA0, 0xA6);
        private static SolidColorBrush C_Border => Res("ChromeDividerBrush", 0x3C, 0x40, 0x43);

        private static SolidColorBrush Res(string key, byte r, byte g, byte b)
        {
            try
            {
                if (System.Windows.Application.Current?.Resources[key] is SolidColorBrush br)
                    return br;
            }
            catch { }
            return new SolidColorBrush(Color.FromRgb(r, g, b));
        }
        private static readonly FontFamily      F_UI      = new("Segoe UI");
        private static readonly FontFamily      F_MDL2    = new("Segoe MDL2 Assets");

        public OmniboxPopup(FrameworkElement anchor)
        {
            _list = new StackPanel { Background = C_Bg };

            _container = new Border
            {
                Child        = _list,
                Background   = C_Bg,
                CornerRadius = new CornerRadius(12),
                BorderBrush  = C_Border,
                BorderThickness = new Thickness(1),
                Effect       = new DropShadowEffect
                {
                    ShadowDepth = 0,
                    BlurRadius  = 24,
                    Color       = Colors.Black,
                    Opacity     = 0.18
                }
            };

            _popup = new Popup
            {
                Child              = _container,
                PlacementTarget    = anchor,
                Placement          = PlacementMode.Bottom,
                StaysOpen          = true,
                AllowsTransparency = true,
                PopupAnimation     = PopupAnimation.None,
                HorizontalOffset   = 0,
                VerticalOffset     = 4,
            };

            anchor.SizeChanged += (_, __) =>
            {
                _container.MinWidth = anchor.ActualWidth;
                _container.MaxWidth = anchor.ActualWidth;
            };
        }

        public bool IsOpen => _popup.IsOpen;

        public void Update(string query)
        {
            _items = Build(query);
            if (_items.Count == 0) { Close(); return; }
            // Refresh theme colours each time popup opens
            _container.Background  = C_Bg;
            _container.BorderBrush = C_Border;
            _list.Background       = C_Bg;
            Rebuild();
            _container.MinWidth = (_popup.PlacementTarget as FrameworkElement)?.ActualWidth ?? 400;
            _container.MaxWidth = _container.MinWidth;
            _popup.IsOpen = true;
        }

        public void Close()
        {
            _popup.IsOpen = false;
            _hovered = -1;
        }

        public bool HandleKey(Key key)
        {
            if (!_popup.IsOpen) return false;
            if (key == Key.Down)  { Hover(Math.Min(_hovered + 1, _items.Count - 1)); return true; }
            if (key == Key.Up)    { Hover(Math.Max(_hovered - 1, 0));                return true; }
            if (key == Key.Escape){ Close(); return true; }
            if (key == Key.Enter && _hovered >= 0)
            {
                Committed?.Invoke(this, _items[_hovered].Target);
                Close();
                return true;
            }
            return false;
        }

        // ── Build suggestions ─────────────────────────────────────────

        private List<OmniItem> Build(string q)
        {
            var result = new List<OmniItem>();
            if (string.IsNullOrWhiteSpace(q)) return result;

            var cfg       = SettingsManager.Instance.Settings;
            var searchUrl = cfg.SearchEngineUrl + Uri.EscapeDataString(q);
            var engine    = cfg.DefaultSearchEngine ?? "Google";

            // 1. Search suggestion (always first)
            result.Add(new OmniItem(
                "\uE721", "#FF1A73E8",
                q, $"Search {engine}",
                searchUrl, true));

            // 2. Direct URL if it looks like a domain
            var parsed = UrlHelper.ParseInput(q, cfg.SearchEngineUrl);
            if (parsed != searchUrl)
                result.Add(new OmniItem(
                    "\uE774", "#FF34A853",
                    parsed, "Go to website",
                    parsed, false));

            // 3. History matches
            var ql = q.ToLowerInvariant();
            foreach (var h in HistoryManager.Instance.Search(ql).Take(5))
                result.Add(new OmniItem(
                    "\uE81C", "#FF5F6368",
                    string.IsNullOrEmpty(h.Title) ? h.Url : h.Title,
                    h.Url, h.Url, false, h.Id));

            // 4. Bookmark matches
            foreach (var b in BookmarkManager.Instance.GetAll()
                .Where(b => b.Title.ToLower().Contains(ql) || b.Url.ToLower().Contains(ql))
                .Take(3))
                result.Add(new OmniItem(
                    "\uE734", "#FFFBBC05",
                    b.Title, b.Url,
                    b.Url, false));

            return result.Take(8).ToList();
        }

        // ── Render ────────────────────────────────────────────────────

        private void Rebuild()
        {
            _list.Children.Clear();
            _hovered = -1;

            // Padding at top
            _list.Children.Add(new Border { Height = 6, Background = C_Bg });

            for (int i = 0; i < _items.Count; i++)
                _list.Children.Add(MakeRow(_items[i], i));

            // Padding at bottom
            _list.Children.Add(new Border { Height = 6, Background = C_Bg });
        }

        private Border MakeRow(OmniItem item, int idx)
        {
            // Icon circle (like Google's colored icon pill)
            var iconCircle = new Border
            {
                Width        = 32,
                Height       = 32,
                CornerRadius = new CornerRadius(16),
                Background   = ParseBrush(item.IconBg, Color.FromRgb(0x5F, 0x63, 0x68)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment   = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text              = item.Icon,
                    FontFamily        = F_MDL2,
                    FontSize          = 14,
                    Foreground        = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment   = VerticalAlignment.Center
                }
            };

            // Title (bold for search, normal for others)
            var title = new TextBlock
            {
                Text         = item.Title,
                FontFamily   = F_UI,
                FontSize     = 13,
                FontWeight   = item.IsSearch ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground   = C_Text,
                TextTrimming = TextTrimming.CharacterEllipsis,
            };

            // Sub-label
            var sub = new TextBlock
            {
                Text         = item.Sub,
                FontFamily   = F_UI,
                FontSize     = 11,
                Foreground   = C_Sub,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin       = new Thickness(0, 2, 0, 0)
            };

            var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            textStack.Children.Add(title);
            textStack.Children.Add(sub);

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(item.HistoryId != null ? 36 : 8) });
            Grid.SetColumn(iconCircle, 0);
            Grid.SetColumn(textStack,  1);
            grid.Children.Add(iconCircle);
            grid.Children.Add(textStack);

            if (item.HistoryId != null)
            {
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
                    e.Handled = true;
                    HistoryManager.Instance.Remove(item.HistoryId);
                    // Re-fetch suggestions with same query
                    var query = (_popup.PlacementTarget as System.Windows.Controls.TextBox)?.Text ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(query)) Update(query);
                    else Close();
                };
            }

            var row = new Border
            {
                Child      = grid,
                Background = Brushes.Transparent,
                Padding    = new Thickness(8, 7, 16, 7),
                Cursor     = Cursors.Hand,
                Tag        = idx
            };

            row.MouseEnter        += (_, __) => Hover(idx);
            row.MouseLeave        += (_, __) => { if (_hovered == idx) { _hovered = -1; row.Background = Brushes.Transparent; } };
            row.MouseLeftButtonUp += (_, __) => { Committed?.Invoke(this, item.Target); Close(); };

            return row;
        }

        private static SolidColorBrush ParseBrush(string hex, Color fallback)
        {
            try
            {
                if (ColorConverter.ConvertFromString(hex) is Color c)
                    return new SolidColorBrush(c);
            }
            catch { }
            return new SolidColorBrush(fallback);
        }

        private void Hover(int idx)
        {
            // Clear all rows (skip first and last padding borders)
            for (int i = 1; i < _list.Children.Count - 1; i++)
                if (_list.Children[i] is Border b) b.Background = Brushes.Transparent;

            _hovered = idx;
            // +1 because index 0 is the top padding border
            if (_list.Children[idx + 1] is Border hb) hb.Background = C_Hover;
        }
    }
}
