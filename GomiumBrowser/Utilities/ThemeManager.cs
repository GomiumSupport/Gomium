using System.Windows;
using System.Windows.Media;
using GomiumBrowser.Settings;

namespace GomiumBrowser.Utilities
{
    public static class ThemeManager
    {
        public static void Apply(bool dark, string accentHex)
        {
            var res = Application.Current.Resources;

            if (dark)
            {
                Set(res, "ChromeTabBarBrush",       "#FF202124");
                Set(res, "ChromeToolbarBrush",      "#FF1F1F1F");
                Set(res, "ChromeTabActiveBrush",    "#FF3C4043");
                Set(res, "ChromeTabHoverBrush",     "#FF4A4D51");
                Set(res, "ChromeTabInactiveBrush",  "#FF202124");
                Set(res, "ChromeDividerBrush",      "#FF3C4043");
                Set(res, "ForegroundBrush",         "#FFE8EAED");
                Set(res, "OmniboxForegroundBrush",  "#FFE8EAED");
                Set(res, "NewTabBgBrush",           "#FF202124");
                Set(res, "SubtleFgBrush",           "#FF9AA0A6");
                Set(res, "OmniboxBgBrush",          "#FF3C4043");
                Set(res, "OmniboxFocusBrush",       "#FF4A4D51");
                Set(res, "OmniboxBorderBrush",      "#FF5F6368");
                Set(res, "ButtonHoverBrush",        "#FF4A4D51");
                Set(res, "ButtonPressBrush",        "#FF5F6368");
                Set(res, "NavBtnHoverBrush",        "#33FFFFFF");
                Set(res, "InputBgBrush",            "#FF3C4043");
                Set(res, "InputBorderBrush",        "#FF5F6368");
                Set(res, "TabBarBrush",             "#FF202124");
                Set(res, "ToolbarBrush",            "#FF292A2D");
                Set(res, "TabActiveBrush",          "#FF3C4043");
                Set(res, "TabHoverBrush",           "#FF4A4D51");
                Set(res, "TabInactiveBrush",        "#FF202124");
                Set(res, "BorderBrush",             "#FF3C4043");
                Set(res, "SuccessBrush",            "#FF34A853");
                Set(res, "ErrorBrush",              "#FFCF6679");
            }
            else
            {
                Set(res, "ChromeTabBarBrush",       "#FFDEE1E6");
                Set(res, "ChromeToolbarBrush",      "#FFFFFFFF");
                Set(res, "ChromeTabActiveBrush",    "#FFFFFFFF");
                Set(res, "ChromeTabHoverBrush",     "#FFD3D5DB");
                Set(res, "ChromeTabInactiveBrush",  "#00000000");
                Set(res, "ChromeDividerBrush",      "#FFE0E0E0");
                Set(res, "ForegroundBrush",         "#FF202124");
                Set(res, "OmniboxForegroundBrush",  "#FF202124");
                Set(res, "NewTabBgBrush",           "#FFFFFFFF");
                Set(res, "SubtleFgBrush",           "#FF5F6368");
                Set(res, "OmniboxBgBrush",          "#FFF1F3F4");
                Set(res, "OmniboxFocusBrush",       "#FFFFFFFF");
                Set(res, "OmniboxBorderBrush",      "#FFE0E0E0");
                Set(res, "ButtonHoverBrush",        "#FFE8EAED");
                Set(res, "ButtonPressBrush",        "#FFDADCE0");
                Set(res, "NavBtnHoverBrush",        "#1F000000");
                Set(res, "InputBgBrush",            "#FFF1F3F4");
                Set(res, "InputBorderBrush",        "#FFE0E0E0");
                Set(res, "TabBarBrush",             "#FFDEE1E6");
                Set(res, "ToolbarBrush",            "#FFFFFFFF");
                Set(res, "TabActiveBrush",          "#FFFFFFFF");
                Set(res, "TabHoverBrush",           "#FFD3D5DB");
                Set(res, "TabInactiveBrush",        "#00000000");
                Set(res, "BorderBrush",             "#FFE0E0E0");
                Set(res, "SuccessBrush",            "#FF188038");
                Set(res, "ErrorBrush",              "#FFD93025");
            }

            Set(res, "AccentColorBrush",        accentHex);
            Set(res, "OmniboxFocusBorderBrush", accentHex);

            // Action color — used for active elements like X buttons, checkmarks
            try
            {
                var c = (System.Windows.Media.Color)
                    System.Windows.Media.ColorConverter.ConvertFromString(accentHex)!;
                // Light tint for hover backgrounds
                var tintBrush = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromArgb(30, c.R, c.G, c.B));
                res["AccentTintBrush"] = tintBrush;
            }
            catch { Set(res, "AccentTintBrush", "#1E1A73E8"); }
            // Selection highlight — tinted version of accent
            try
            {
                var accent = (System.Windows.Media.Color)
                    System.Windows.Media.ColorConverter.ConvertFromString(accentHex)!;
                var selColor = System.Windows.Media.Color.FromArgb(
                    60, accent.R, accent.G, accent.B);
                var selBrush = new System.Windows.Media.SolidColorBrush(selColor);
                res["AccentBlueLightBrush"] = selBrush;
            }
            catch
            {
                Set(res, "AccentBlueLightBrush", dark ? "#3D1A73E8" : "#FFD2E3FC");
            }
        }

        // KEY FIX: replace the brush object entirely instead of mutating its Color
        // (WPF freezes brushes in ResourceDictionary, making .Color = x a no-op)
        private static void Set(ResourceDictionary res, string key, string hex)
        {
            try
            {
                var color = (Color)ColorConverter.ConvertFromString(hex)!;
                var brush = new SolidColorBrush(color);
                // Do NOT freeze — we need it to stay mutable for future theme changes
                res[key] = brush;
            }
            catch { }
        }

        public static void ApplyFromSettings()
        {
            var s = SettingsManager.Instance.Settings;
            Apply(s.IsDarkMode, s.AccentColor ?? "#FF1A73E8");
        }
    }
}
