using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using TaskFlowSystem.Models;
using TaskFlowSystem.Services;

namespace TaskFlowSystem.UserControls
{
    /// <summary>
    /// Логика взаимодействия для ChatConversationView.xaml
    /// </summary>
    public partial class ChatConversationView : UserControl
    {
        private readonly ChatConnectionService _chatConnectionService;
        private readonly LocalProfile _currentProfile;
        private readonly LocalProfile _selectedProfile;
        private bool _isJoined;

        public ObservableCollection<Message> Messages { get; set; }
        public string ChatName { get; private set; }
        public string ChatId { get; private set; }
        public LocalProfile Profile { get; private set; }

        public ChatConversationView(
            ChatConnectionService chatConnectionService,
            LocalProfile currentProfile,
            LocalProfile selectedProfile)
        {
            InitializeComponent();
            _chatConnectionService = chatConnectionService;
            _currentProfile = currentProfile;
            _selectedProfile = selectedProfile;
            Profile = selectedProfile;
            ChatName = selectedProfile == null ? "" : selectedProfile.Name;
            ChatId = CreateChatId(currentProfile, selectedProfile);
            Messages = new ObservableCollection<Message>();
            DataContext = this;

            _chatConnectionService.OnMessageReceived += OnMessageReceived;
            Messages.CollectionChanged += Messages_CollectionChanged;
            Loaded += ConversationView_Loaded;
            Unloaded += ConversationView_Unloaded;
        }

        private async void ConversationView_Loaded(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ChatId) || _isJoined)
            {
                return;
            }

            try
            {
                await _chatConnectionService.ConnectAsync();
                await _chatConnectionService.JoinChatAsync(ChatId);
                _isJoined = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения к диалогу: {ex.Message}");
            }
        }

        private async void ConversationView_Unloaded(object sender, RoutedEventArgs e)
        {
            _chatConnectionService.OnMessageReceived -= OnMessageReceived;
            Messages.CollectionChanged -= Messages_CollectionChanged;

            if (!_isJoined)
            {
                return;
            }

            try
            {
                await _chatConnectionService.LeaveChatAsync(ChatId);
            }
            catch
            {
                // Соединение могло быть закрыто раньше выхода из группы.
            }
            finally
            {
                _isJoined = false;
            }
        }

        private void Messages_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    MessagesScrollViewer.ScrollToEnd();
                }),
                DispatcherPriority.Background
            );
        }

        private void OnMessageReceived(string userName, string message, DateTime sentAt)
        {
            Dispatcher.Invoke(() =>
            {
                Messages.Add(new Message
                {
                    SenderName = userName,
                    MessageText = message,
                    SentAt = sentAt,
                    IsMine = _currentProfile != null &&
                             string.Equals(userName, _currentProfile.Name, StringComparison.OrdinalIgnoreCase)
                });
            });
        }

        private async void SendButton_Click(object sender, RoutedEventArgs e)
        {
            string message = MessageInputBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(message)) return;

            if (_currentProfile == null || string.IsNullOrWhiteSpace(ChatId))
            {
                MessageBox.Show("Не удалось определить текущего пользователя или чат.");
                return;
            }

            try
            {
                await _chatConnectionService.SendMessageAsync(ChatId, _currentProfile.Name, message);
                MessageInputBox.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка отправки: {ex.Message}");
            }
        }

        private static string CreateChatId(LocalProfile firstProfile, LocalProfile secondProfile)
        {
            if (firstProfile == null || secondProfile == null ||
                string.IsNullOrWhiteSpace(firstProfile.Id) ||
                string.IsNullOrWhiteSpace(secondProfile.Id))
            {
                return null;
            }

            var ids = new[] { firstProfile.Id, secondProfile.Id };
            Array.Sort(ids, StringComparer.OrdinalIgnoreCase);
            return "private-" + ids[0] + "-" + ids[1];
        }
    }
}
