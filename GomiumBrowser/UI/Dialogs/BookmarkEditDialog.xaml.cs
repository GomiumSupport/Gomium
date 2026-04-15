using System.Windows;
using GomiumBrowser.Models;

namespace GomiumBrowser.UI.Dialogs
{
    public partial class BookmarkEditDialog : Window
    {
        public BookmarkItem? Result { get; private set; }
        private readonly BookmarkItem _item;

        public BookmarkEditDialog(BookmarkItem item)
        {
            InitializeComponent();
            _item = item;
            NameBox.Text = item.Title;
            UrlBox.Text  = item.Url;
        }

        private void Save_Click(object s, RoutedEventArgs e)
        {
            _item.Title = NameBox.Text.Trim();
            _item.Url   = UrlBox.Text.Trim();
            Result = _item;
            DialogResult = true;
        }

        private void Cancel_Click(object s, RoutedEventArgs e)
            => DialogResult = false;
    }
}
