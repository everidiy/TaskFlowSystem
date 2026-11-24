using Microsoft.AspNetCore.SignalR.Client;
using System;
using System.Threading.Tasks;

namespace TaskFlowSystem.Services
{
    public class ChatConnectionService
    {
        private readonly HubConnection _connection;

        public event Action<string, string, DateTime> OnMessageReceived;

        public ChatConnectionService(string serverUrl)
        {
            _connection = new HubConnectionBuilder()
                .WithUrl(serverUrl)
                .WithAutomaticReconnect()
                .Build();

            // Получение сообщения от сервера
            _connection.On<string, string, DateTime>("ReceiveMessage", (userName, message, sentAt) =>
            {
                OnMessageReceived?.Invoke(userName, message, sentAt);
            });
        }

        //Подключение к серверу
        public async Task ConnectAsync()
        {
            if (_connection.State == HubConnectionState.Disconnected)
            {
                await _connection.StartAsync();
            }
        }

        //Вход в чат
        public async Task JoinChatAsync(string chatId)
        {
            await _connection.InvokeAsync("JoinChat", chatId);
        }

        // Выход из чата
        public async Task LeaveChatAsync(string chatId)
        {
            await _connection.InvokeAsync("LeaveChat", chatId);
        }

        //Отправка сообщения в чат
        public async Task SendMessageAsync(string chatId, string userName, string message)
        {
            await _connection.InvokeAsync("SendMessage", chatId, userName, message);
        }

        //Отключение от сервера
        public async Task DisconnectAsync()
        {
            if (_connection.State != HubConnectionState.Disconnected)
            {
                await _connection.StopAsync();
            }
        }
    }
}
