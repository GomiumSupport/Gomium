using System.Windows;
using System.Windows.Controls;
using GomiumBrowser.History;
using GomiumBrowser.Models;

namespace GomiumBrowser.Pages
{
    public partial class HistoryPage : Page
    {
        public HistoryPage()
        {
            InitializeComponent();
            LoadHistory();
        }

        private void LoadHistory(string query = "")
        {
            var items = string.IsNullOrEmpty(query)
                ? (System.Collections.Generic.IEnumerable<HistoryItem>)HistoryManager.Instance.GetAll()
                : HistoryManager.Instance.Search(query);
            HistoryList.ItemsSource = items;
        }

        private void ShowHistory_Click(object s, RoutedEventArgs e) => LoadHistory();

        private void SearchBox_TextChanged(object s, TextChangedEventArgs e)
            => LoadHistory(SearchBox.Text);

        private void ClearHistory_Click(object s, RoutedEventArgs e)
        {
            if (MessageBox.Show("Clear all browsing history?", "Gomium",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                HistoryManager.Instance.Clear();
                LoadHistory();
            }
        }

        private void DeleteHistoryItem_Click(object s, RoutedEventArgs e)
        {
            if (s is Button btn && btn.Tag is string id)
            {
                HistoryManager.Instance.Remove(id);
                LoadHistory(SearchBox.Text);
            }
        }

        private void HistoryList_DoubleClick(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (HistoryList.SelectedItem is HistoryItem item)
                if (Application.Current.MainWindow is UI.MainWindow mw)
                    mw.NavigateCurrentTab(item.Url);
        }
    }
}
