using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GomiumBrowser.Pages
{
    public partial class GetStartedPage : Page
    {
        public GetStartedPage() { InitializeComponent(); }

        private void GetStarted_Click(object s, RoutedEventArgs e)
        {
            if (Application.Current.MainWindow is UI.MainWindow mw)
                mw.NavigateCurrentTab("internal://newtab");
        }

        private void Card_Profiles(object s, MouseButtonEventArgs e)
        {
            if (Application.Current.MainWindow is UI.MainWindow mw)
                mw.OpenProfileFromGetStarted();
        }

        private void Card_Theme(object s, MouseButtonEventArgs e)
        {
            if (Application.Current.MainWindow is UI.MainWindow mw)
                mw.OpenThemeFromGetStarted();
        }

        private void Card_Import(object s, MouseButtonEventArgs e)
        {
            if (Application.Current.MainWindow is UI.MainWindow mw)
                mw.NavigateCurrentTab("internal://bookmarks");
        }

        private void Card_Settings(object s, MouseButtonEventArgs e)
        {
            if (Application.Current.MainWindow is UI.MainWindow mw)
                mw.NavigateCurrentTab("internal://settings");
        }
    }
}
