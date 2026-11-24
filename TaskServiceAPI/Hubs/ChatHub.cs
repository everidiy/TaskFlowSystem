using Microsoft.AspNetCore.SignalR;

namespace TaskServiceAPI.Hubs
{
    public class ChatHub : Hub
    {
        //Подключение клиента к чату
        public async Task JoinChat(string chatId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, chatId);
        }

        //Отключение клиента от чата
        public async Task LeaveChat(string chatId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, chatId);
        }

        //Отправка сообщения в чат
        public async Task SendMessage(string chatId, string userName, string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            await Clients.Group(chatId).SendAsync("ReceiveMessage", userName, message, DateTime.UtcNow);
        }
    }
}
