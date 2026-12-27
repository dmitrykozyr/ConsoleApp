using Microsoft.AspNetCore.SignalR;

namespace SignalR;

public class ChatHub : Hub
{
    // Отправляем сообщение всем подключенным клиентам
    public async Task SendToClientsAll(string user, string message) =>
        await Clients.All.SendAsync("ReceiveMessage", user, message);

    // Всем, кроме отправителя
    public async Task SendToClientsOthers(string user, string message) =>
        await Clients.Others.SendAsync("ReceiveMessage", user, message);

    // Только отправителю
    public async Task SendToToClientsCaller(string user, string message) =>
        await Clients.Caller.SendAsync("ReceiveMessage", user, message);

    // Конкретному клиенту
    public async Task SendToClientsClient(string user, string message, string connectionId) =>
        await Clients.Client(connectionId).SendAsync("ReceiveMessage", user, message);
}
