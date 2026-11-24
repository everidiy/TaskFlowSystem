using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskFlowSystem.Models;
using TaskFlowSystem.Services;

namespace TaskFlowSystem.UserControls
{
    /// <summary>
    /// Логика взаимодействия для ChatView.xaml
    /// </summary>
    public partial class ChatView : UserControl
    {
        private readonly ChatConnectionService _chatConnectionService;
        private readonly ICollectionView _usersView;

        public ObservableCollection<LocalProfile> Users { get; private set; }
        public LocalProfile CurrentProfile { get; private set; }

        public ChatView()
        {
            InitializeComponent();

            Users = new ObservableCollection<LocalProfile>();
            DataContext = this;
            _usersView = CollectionViewSource.GetDefaultView(Users);
            _usersView.Filter = FilterUser;

            _chatConnectionService = new ChatConnectionService("https://localhost:7216/hubs/chat"); 

            Loaded += ChatView_Loaded;
        }

        private async void ChatView_Loaded(object sender, RoutedEventArgs e)
        {
            LoadUsers();

            try
            {
                await _chatConnectionService.ConnectAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при подключении к серверу: {ex.Message}");
            }
        }

        private void LoadUsers()
        {
            try
            {
                Users.Clear();
                var profiles = ProfileStore.Load();
                var activeId = ProfileStore.GetActiveId();

                CurrentProfile = profiles.FirstOrDefault(profile =>
                    string.Equals(profile.Id, activeId, StringComparison.OrdinalIgnoreCase));

                foreach (var profile in profiles)
                {
                    if (CurrentProfile != null && string.Equals(profile.Id, CurrentProfile.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        continue; // Пропускаем текущий профиль
                    }
                    Users.Add(profile);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось загрузить локальных пользователей: {ex.Message}");
            }
        }

        private bool FilterUser(object item)
        {
            var profile = item as LocalProfile;
            var query = UserSearchBox == null ? string.Empty : UserSearchBox.Text.Trim();

            if (profile == null || string.IsNullOrWhiteSpace(query))
            {
                return profile != null;
            }

            return (profile.Name ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   (profile.Description ?? string.Empty).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void UserSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            _usersView.Refresh();
        }

        private void UserButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var profile = button == null ? null : button.DataContext as LocalProfile;
            if (profile == null)
            {
                return;
            }

            ConversationHost.Content = new ChatConversationView(_chatConnectionService, CurrentProfile, profile);
            ConversationHost.Visibility = Visibility.Visible;
        }

        private async void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            await _chatConnectionService.ConnectAsync();

            MessageBox.Show("Подключение установлено!");
        }

    }

    public sealed class AvatarBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var profile = value as LocalProfile;
            if (profile == null)
            {
                return ProfileColors.CreateBrush(null);
            }

            Brush avatarBrush = ProfileAvatar.TryCreateBrush(profile.AvatarFile, 96);
            return avatarBrush ?? ProfileColors.CreateBrush(profile.Color);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public sealed class AvatarInitialVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var profile = value as LocalProfile;
            Brush avatarBrush = profile == null ? null : ProfileAvatar.TryCreateBrush(profile.AvatarFile, 96);
            return avatarBrush == null ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
