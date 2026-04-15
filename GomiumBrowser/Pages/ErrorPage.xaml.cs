using System.Windows;
using System.Windows.Controls;

namespace GomiumBrowser.Pages
{
    public partial class ErrorPage : Page
    {
        public ErrorPage(string message = "The server IP address could not be found.")
        {
            InitializeComponent();
            ErrorMessageBlock.Text = message;
            ErrorCodeBlock.Text    = "ERR_CONNECTION_FAILED";
        }

        private void Retry_Click(object s, RoutedEventArgs e)
        {
            if (NavigationService?.CanGoBack == true)
                NavigationService.GoBack();
        }
    }
}
