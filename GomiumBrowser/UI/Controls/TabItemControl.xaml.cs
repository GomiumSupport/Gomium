using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using GomiumBrowser.Tabs;

namespace GomiumBrowser.UI.Controls
{
    public partial class TabItemControl : UserControl
    {
        public BrowserTab? BrowserTab { get; private set; }

        public event EventHandler? TabCloseRequested;
        public event EventHandler? TabSelected;

        // Chrome colours — read from dynamic resources so theme changes apply
        private static Color C_Active   => GetColor("ChromeTabActiveBrush",  0xFF, 0xFF, 0xFF);
        private static Color C_Hover    => GetColor("ChromeTabHoverBrush",   0xCB, 0xCD, 0xD3);
        private static Color C_Inactive => GetColor("ChromeTabBarBrush",     0xDE, 0xE1, 0xE6);
        private static Color C_Border   => GetColor("ChromeDividerBrush",    0xB8, 0xBB, 0xC2);

        private static Color GetColor(string key, byte r, byte g, byte b)
        {
            try
            {
                if (System.Windows.Application.Current?.Resources[key] is SolidColorBrush br)
                    return br.Color;
            }
            catch { }
            return Color.FromRgb(r, g, b);
        }

        private bool _hovered;

        public TabItemControl()
        {
            InitializeComponent();

            SizeChanged += (_, __) => DrawShape();

            MouseLeftButtonDown += (_, e) =>
            {
                if (e.ChangedButton == MouseButton.Left)
                    TabSelected?.Invoke(this, EventArgs.Empty);
            };
            MouseDown += (_, e) =>
            {
                if (e.MiddleButton == MouseButtonState.Pressed)
                    TabCloseRequested?.Invoke(this, EventArgs.Empty);
            };
            MouseEnter += (_, __) =>
            {
                _hovered = true;
                CloseButton.Opacity = 1;
                if (BrowserTab?.IsSelected != true) DrawShape();
            };
            MouseLeave += (_, __) =>
            {
                _hovered = false;
                if (BrowserTab?.IsSelected != true)
                {
                    CloseButton.Opacity = 0;
                    DrawShape();
                }
            };
        }

        public void SetTab(BrowserTab tab)
        {
            BrowserTab  = tab;
            DataContext = tab;
            tab.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(BrowserTab.IsSelected))
                    Dispatcher.Invoke(() => { DrawShape(); UpdateConnector(); });
            };
        }

        // ── Chrome trapezoid shape ────────────────────────────────────
        // Chrome's tab is a rounded trapezoid:
        //  - flat bottom edge
        //  - top edge is flat
        //  - left/right sides curve inward at the bottom with a bezier
        public void RefreshTheme()
        {
            DrawShape();
            UpdateConnector();
        }

        private void DrawShape()
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 0 || h <= 0) return;

            bool active   = BrowserTab?.IsSelected == true;
            bool hov      = _hovered && !active;

            // The trapezoid insets at the bottom — Chrome uses ~14px horizontal taper
            const double taper  = 14.0;
            const double radius = 8.0;  // top corner radius

            // Points (left side, bottom to top):
            // BL: (0, h)
            // Curve up-left to top-left corner
            // TL: (taper + radius, 0)  rounded
            // TR: (w - taper - radius, 0) rounded
            // Curve down-right to bottom-right
            // BR: (w, h)

            var fig = new PathFigure { IsClosed = true };
            fig.StartPoint = new Point(0, h);

            // Left side: bezier curve from bottom-left up to top-left
            fig.Segments.Add(new BezierSegment(
                new Point(taper * 0.5, h),
                new Point(taper, radius * 1.5),
                new Point(taper + radius, 0),
                true));

            // Top edge (left to right)
            fig.Segments.Add(new LineSegment(new Point(w - taper - radius, 0), true));

            // Right side: bezier curve from top-right down to bottom-right
            fig.Segments.Add(new BezierSegment(
                new Point(w - taper, radius * 1.5),
                new Point(w - taper * 0.5, h),
                new Point(w, h),
                true));

            // Bottom edge back to start (bottom-left)
            fig.Segments.Add(new LineSegment(new Point(0, h), true));

            var geo = new PathGeometry();
            geo.Figures.Add(fig);

            // Fill color
            Color fill = active ? C_Active : (hov ? C_Hover : C_Inactive);
            TabShape.Data   = geo;
            TabShape.Fill   = new SolidColorBrush(fill);

            if (active)
            {
                // Active: white fill, subtle shadow, dark border
                TabShape.Stroke          = new SolidColorBrush(C_Border);
                TabShape.StrokeThickness = 1;
                TabShadow.BlurRadius     = 8;
                TabShadow.Opacity        = 0.15;
                ContentGrid.Margin       = new Thickness(18, 0, 20, 2);
            }
            else
            {
                TabShape.Stroke          = hov
                    ? new SolidColorBrush(C_Border)
                    : new SolidColorBrush(Colors.Transparent);
                TabShape.StrokeThickness = hov ? 1 : 0;
                TabShadow.BlurRadius     = 0;
                TabShadow.Opacity        = 0;
                ContentGrid.Margin       = new Thickness(18, 0, 20, 2);
            }

            UpdateConnector();
        }

        private void UpdateConnector()
        {
            bool active = BrowserTab?.IsSelected == true;
            ActiveConnector.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            if (active)
            {
                var toolbarColor = GetColor("ChromeToolbarBrush", 0xFF, 0xFF, 0xFF);
                ActiveConnector.Fill = new SolidColorBrush(toolbarColor);
            }
            CloseButton.Opacity        = (active || _hovered) ? 1 : 0;
        }

        private void CloseButton_Click(object s, RoutedEventArgs e)
        {
            e.Handled = true;
            TabCloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
