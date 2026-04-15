using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GomiumBrowser.Pages
{
    public partial class ExtensionsPage : Page
    {
        public ExtensionsPage()
        {
            InitializeComponent();
            Dispatcher.InvokeAsync(LoadExtensions,
                System.Windows.Threading.DispatcherPriority.Background);
        }

        private void LoadExtensions()
        {
            ExtList.ItemsSource = new ObservableCollection<ExtensionItem>
            {
                new("AdBlock — Best Ad Blocker", "Block ads and pop-ups on YouTube, Facebook and everywhere else.", "\uE72E", "#FFFF3D00"),
                new("1Password",              "Password manager and secure digital wallet.",  "\uE72D", "#FF0073EC"),
                new("uBlock Origin",          "Efficient wide-spectrum content blocker.",     "\uE72E", "#FF0F7B0F"),
                new("Dark Reader",            "Dark mode for every website.",                  "\uE793", "#FF1C1C2E"),
                new("Bitwarden",              "Open source password manager.",                "\uE72D", "#FF175DDC"),
                new("Grammarly",              "Writing assistant for spelling and grammar.",  "\uE8D2", "#FF15AF86"),
                new("Honey",                  "Automatic coupon finder for online shopping.", "\uE8C6", "#FFD4451D"),
                new("Video Speed Controller", "Adjust HTML5 video playback speed.",           "\uE714", "#FF6B2FBE"),
                new("JSONView",               "Format and highlight JSON in the browser.",    "\uE943", "#FF0059B3"),
                new("React Developer Tools",  "Inspect React component hierarchies.",         "\uE943", "#FF20B2AA"),
                new("Wappalyzer",             "Identify technologies used on websites.",      "\uE948", "#FF6C3FC7"),
            };
        }

        private void ShowInstalled_Click(object s, RoutedEventArgs e) { }

        // Open Chrome Web Store in the system default browser (e.g. real Chrome)
        private void OpenInChrome_Click(object s, RoutedEventArgs e)
        {
            try { Process.Start(new ProcessStartInfo("https://chromewebstore.google.com") { UseShellExecute = true }); }
            catch { }
        }

        // Open Edge Add-ons store in the system default browser
        private void OpenInEdge_Click(object s, RoutedEventArgs e)
        {
            try { Process.Start(new ProcessStartInfo("https://microsoftedge.microsoft.com/addons") { UseShellExecute = true }); }
            catch { }
        }
    }

    public class ExtensionItem : INotifyPropertyChanged
    {
        public string Name        { get; }
        public string Description { get; }
        public string Icon        { get; }
        public string IconBg      { get; }
        public SolidColorBrush IconBrush { get; }

        public ExtensionItem(string name, string desc, string icon, string iconBg)
        {
            Name = name; Description = desc; Icon = icon; IconBg = iconBg;
            try { IconBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(iconBg)); }
            catch { IconBrush = new SolidColorBrush(Colors.Gray); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? n = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }
}
