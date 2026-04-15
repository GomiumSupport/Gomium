using System;
using System.Text.RegularExpressions;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using GomiumBrowser.Models;
using GomiumBrowser.Utilities;

namespace GomiumBrowser.UI.Dialogs
{
    public partial class ProfileDialog : Window
    {
        private UserProfile? _editingProfile;   // null = adding new
        private string _selectedColor = "#FF1A73E8";

        public ProfileDialog(UserProfile current, Point screenPos)
        {
            InitializeComponent();
            Left = screenPos.X - Width - 4;
            Top  = screenPos.Y + 4;
            if (Left < 0) Left = 4;
            RebuildProfileList();
        }

        // ── Profile list ──────────────────────────────────────────────
        private void RebuildProfileList()
        {
            ProfileListPanel.Children.Clear();
            var current  = ProfileManager.Current;
            var profiles = ProfileManager.GetAllProfiles();

            foreach (var p in profiles)
            {
                var row = MakeProfileRow(p, p.Id == current.Id);
                ProfileListPanel.Children.Add(row);
            }

            // Guest row
            var guestRow = MakeGuestRow(current.IsGuest);
            ProfileListPanel.Children.Add(guestRow);

            ViewProfiles.Visibility     = Visibility.Visible;
            ViewEditProfile.Visibility  = Visibility.Collapsed;
        }

        private UIElement MakeProfileRow(UserProfile p, bool isActive)
        {
            var grid = new Grid { Margin = new Thickness(12, 2, 12, 2), Cursor = Cursors.Hand };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            // Avatar
            var avatarBg = new Border
            {
                Width = 36, Height = 36, CornerRadius = new CornerRadius(18),
                Background = ParseBrush(p.AvatarColor),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment   = VerticalAlignment.Center
            };
            var avatarLetter = new TextBlock
            {
                Text = p.AvatarLetter, FontSize = 15, FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment   = VerticalAlignment.Center
            };
            avatarBg.Child = avatarLetter;
            Grid.SetColumn(avatarBg, 0);

            // Name + email
            var nameStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var nameTb = new TextBlock
            {
                Text = p.Name + (isActive ? "  ✓" : ""),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 13,
                FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = isActive
                    ? new SolidColorBrush(Color.FromRgb(0x1A, 0x73, 0xE8))
                    : new SolidColorBrush(Color.FromRgb(0x20, 0x21, 0x24))
            };
            nameStack.Children.Add(nameTb);
            if (!string.IsNullOrEmpty(p.Email))
            {
                nameStack.Children.Add(new TextBlock
                {
                    Text = p.Email, FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(0x5F, 0x63, 0x68)),
                    FontFamily = new FontFamily("Segoe UI")
                });
            }
            Grid.SetColumn(nameStack, 1);

            // More / edit button (⋮)
            var moreBtn = new Button
            {
                Content = "✎", FontSize = 13,
                Foreground = new SolidColorBrush(Color.FromRgb(0x5F, 0x63, 0x68)),
                Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand, Padding = new Thickness(8, 4, 4, 4),
                VerticalAlignment = VerticalAlignment.Center, Opacity = 0
            };
            Grid.SetColumn(moreBtn, 2);

            grid.Children.Add(avatarBg);
            grid.Children.Add(nameStack);
            grid.Children.Add(moreBtn);

            // Hover
            var rowBorder = new Border
            {
                Child = grid, CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent, Padding = new Thickness(4, 5, 4, 5)
            };
            rowBorder.MouseEnter += (_, __) =>
            {
                rowBorder.Background = new SolidColorBrush(Color.FromRgb(0xF1, 0xF3, 0xF4));
                moreBtn.Opacity = 1;
            };
            rowBorder.MouseLeave += (_, __) =>
            {
                rowBorder.Background = Brushes.Transparent;
                moreBtn.Opacity = 0;
            };

            // Click row → switch profile
            rowBorder.MouseLeftButtonUp += (_, e) =>
            {
                if (e.OriginalSource == moreBtn || IsDescendant(moreBtn, e.OriginalSource as DependencyObject))
                    return;
                if (!isActive)
                {
                    ProfileManager.SwitchTo(p);
                    RefreshMainWindow();
                }
                Close();
            };

            // Edit button
            moreBtn.Click += (_, e) =>
            {
                e.Handled = true;
                ShowEditForm(p);
            };

            return rowBorder;
        }

        private UIElement MakeGuestRow(bool isActive)
        {
            var grid = new Grid { Margin = new Thickness(12, 2, 12, 2), Cursor = Cursors.Hand };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var avatarBg = new Border
            {
                Width = 36, Height = 36, CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Color.FromRgb(0x5F, 0x63, 0x68)),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment   = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = "G", FontSize = 15, FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment   = VerticalAlignment.Center
                }
            };
            Grid.SetColumn(avatarBg, 0);

            var nameTb = new TextBlock
            {
                Text = "Guest" + (isActive ? "  ✓" : ""),
                FontFamily = new FontFamily("Segoe UI"), FontSize = 13,
                FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = isActive
                    ? new SolidColorBrush(Color.FromRgb(0x1A, 0x73, 0xE8))
                    : new SolidColorBrush(Color.FromRgb(0x20, 0x21, 0x24)),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(nameTb, 1);

            grid.Children.Add(avatarBg);
            grid.Children.Add(nameTb);

            var rowBorder = new Border
            {
                Child = grid, CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent, Padding = new Thickness(4, 5, 4, 5)
            };
            rowBorder.MouseEnter += (_, __) =>
                rowBorder.Background = new SolidColorBrush(Color.FromRgb(0xF1, 0xF3, 0xF4));
            rowBorder.MouseLeave += (_, __) =>
                rowBorder.Background = Brushes.Transparent;
            rowBorder.MouseLeftButtonUp += (_, __) =>
            {
                ProfileManager.SwitchToGuest();
                RefreshMainWindow();
                Close();
            };
            return rowBorder;
        }

        // ── Add / Edit form ────────────────────────────────────────────
        private void AddProfile_Click(object s, RoutedEventArgs e) => ShowEditForm(null);

        private void GuestMode_Click(object s, RoutedEventArgs e)
        {
            ProfileManager.SwitchToGuest();
            RefreshMainWindow();
            Close();
        }

        private void ShowEditForm(UserProfile? profile)
        {
            _editingProfile = profile;
            _selectedColor  = profile?.AvatarColor ?? "#FF1A73E8";

            EditFormTitle.Text    = profile == null ? "Add profile" : "Edit profile";
            EditNameInput.Text    = profile?.Name  ?? string.Empty;
            EditEmailInput.Text   = profile?.Email ?? string.Empty;
            EditAvatarText.Text   = profile?.AvatarLetter ?? "?";
            EditAvatarBorder.Background = ParseBrush(_selectedColor);

            // Delete button — only show when editing
            DeleteProfileBtn.Visibility = profile == null ? Visibility.Collapsed : Visibility.Visible;

            ViewProfiles.Visibility    = Visibility.Collapsed;
            ViewEditProfile.Visibility = Visibility.Visible;
        }

        private void BackToList_Click(object s, RoutedEventArgs e) => RebuildProfileList();

        private void EditName_Changed(object s, TextChangedEventArgs e)
        {
            var name = EditNameInput.Text.Trim();
            EditAvatarText.Text = string.IsNullOrEmpty(name) ? "?" : name[0].ToString().ToUpper();
        }

        private void ColorPick_Click(object s, MouseButtonEventArgs e)
        {
            if (s is Border b && b.Tag is string color)
            {
                _selectedColor = color;
                EditAvatarBorder.Background = ParseBrush(color);
            }
        }

        private static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        private void EditEmail_Changed(object s, TextChangedEventArgs e)
        {
            var email = EditEmailInput.Text.Trim();
            if (string.IsNullOrEmpty(email) || IsValidEmail(email))
                EmailErrorLabel.Visibility = Visibility.Collapsed;
            else
                EmailErrorLabel.Visibility = Visibility.Visible;
        }

        private void SaveProfile_Click(object s, RoutedEventArgs e)
        {
            var name  = EditNameInput.Text.Trim();
            var email = EditEmailInput.Text.Trim();

            // Validate name
            if (string.IsNullOrWhiteSpace(name))
            {
                EditNameInput.BorderBrush = Brushes.Red;
                EditNameInput.Focus();
                return;
            }
            EditNameInput.ClearValue(System.Windows.Controls.TextBox.BorderBrushProperty);

            // Validate email — required and must be valid format
            if (string.IsNullOrEmpty(email) || !IsValidEmail(email))
            {
                EmailErrorLabel.Visibility = Visibility.Visible;
                EditEmailInput.Focus();
                return;
            }
            EmailErrorLabel.Visibility = Visibility.Collapsed;

            if (_editingProfile == null)
            {
                // Add new profile and switch to it
                var newP = ProfileManager.AddProfile(name, email, _selectedColor);
                ProfileManager.SwitchTo(newP);
            }
            else
            {
                _editingProfile.Name        = name;
                _editingProfile.Email       = email;
                _editingProfile.AvatarColor = _selectedColor;
                _editingProfile.IsSignedIn  = !string.IsNullOrEmpty(email);
                ProfileManager.UpdateProfile(_editingProfile);
                if (ProfileManager.Current.Id == _editingProfile.Id)
                    ProfileManager.SwitchTo(_editingProfile);
            }

            RefreshMainWindow();
            RebuildProfileList();
        }

        private void DeleteProfile_Click(object s, RoutedEventArgs e)
        {
            if (_editingProfile == null) return;

            // Detach both close triggers so MessageBox focus-loss doesn't close us
            _closing = false;
            Deactivated -= Window_Deactivated;

            var snapshot = _editingProfile;
            var res = MessageBox.Show(
                $"Delete profile \"{snapshot.Name}\"?\n\nThis will permanently remove all bookmarks and history for this profile.",
                "Delete profile", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            // Re-attach after MessageBox is gone
            Deactivated += Window_Deactivated;

            if (res != MessageBoxResult.Yes) return;

            ProfileManager.DeleteProfile(snapshot);
            RefreshMainWindow();
            _closing = true;
            Close();
        }

        private void RefreshMainWindow()
        {
            if (Application.Current.MainWindow is UI.MainWindow mw)
                mw.RefreshAfterProfileSwitch();
        }

        private static SolidColorBrush ParseBrush(string hex)
        {
            try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)!); }
            catch { return new SolidColorBrush(Color.FromRgb(0x1A, 0x73, 0xE8)); }
        }

        private static bool IsDescendant(DependencyObject parent, DependencyObject? child)
        {
            while (child != null)
            {
                if (child == parent) return true;
                child = System.Windows.Media.VisualTreeHelper.GetParent(child);
            }
            return false;
        }

        private bool _closing;

        private void Close_Click(object s, RoutedEventArgs e)
        {
            if (_closing) return;
            _closing = true;
            Close();
        }

        private void Window_Deactivated(object s, EventArgs e) { /* do nothing */ }
    }
}
