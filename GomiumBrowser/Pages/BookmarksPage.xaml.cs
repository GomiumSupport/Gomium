using System.Windows;
using System.Windows.Controls;
using GomiumBrowser.Bookmarks;
using GomiumBrowser.Models;

namespace GomiumBrowser.Pages
{
    public partial class BookmarksPage : Page
    {
        public BookmarksPage()
        {
            InitializeComponent();
            Refresh();
        }

        private void Refresh() => BookmarkList.ItemsSource = BookmarkManager.Instance.GetAll();

        private void BookmarkList_DoubleClick(object s, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (BookmarkList.SelectedItem is BookmarkItem item)
                if (Application.Current.MainWindow is UI.MainWindow mw)
                    mw.NavigateCurrentTab(item.Url);
        }

        private void DeleteBookmark_Click(object s, RoutedEventArgs e)
        {
            if (s is Button btn && btn.Tag is string id)
            {
                BookmarkManager.Instance.Remove(id);
                Refresh();
            }
        }

        private void EditBookmark_Click(object s, RoutedEventArgs e)
        {
            if (s is Button btn && btn.Tag is string id)
            {
                var item = BookmarkManager.Instance.GetAll()
                    .FirstOrDefault(b => b.Id == id);
                if (item == null) return;

                var dlg = new UI.Dialogs.BookmarkEditDialog(item) { Owner = Application.Current.MainWindow };
                if (dlg.ShowDialog() == true)
                {
                    BookmarkManager.Instance.Update(dlg.Result!);
                    Refresh();
                }
            }
        }
    }
}
