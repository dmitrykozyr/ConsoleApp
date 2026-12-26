/*
    WebSocket - постоянный канал обмена сообщениями между клиентом и сервером
    Используется в месенджерах


    Обычный HTTP:
    - Клиент отправляет запрос
    - Сервер возвращает ответ
    - Для следующего обмена нужен новый запрос

    WebSocket:
    - После установки соединения обе стороны могут отправлять данные независимо друг от друга


    В HTTP/1.1 клиент начинает с обычного GET-запроса и специальных заголовков:

        GET /chat HTTP/1.1
        Host: example.com
        Upgrade: websocket
        Connection: Upgrade
        Sec-WebSocket-Key: dGhlIHNhbXBsZSBub25jZQ==
        Sec-WebSocket-Version: 13

    Upgrade	                Запрашивает переход на WebSocket
    Connection	            Указывает, что требуется обновление протокола
    Sec-WebSocket-Key	    Случайный nonce для проверки handshake
    Sec-WebSocket-Version	Версия протокола; стандартная — 13


    Сервер писылает ответ:

        HTTP/1.1 101 Switching Protocols
        Upgrade: websocket
        Connection: Upgrade
        Sec-WebSocket-Accept: s3pPLMBiTxaQ9kYGzzhZRbK+xOo=

    101 Switching Protocols - сервер согласился переключить протокол
    для HTTP/1.1 это успешный ответ на WebSocket handshake
    После успешного переключения по этому соединению передаются уже WebSocket-фреймы, а не HTTP-запросы

*/

using System.Net.WebSockets;
using System.Text;

class WebSockets
{
    // Реализация сервера
    //public void ServerWs()
    //{
    //    var builder = WebApplication.CreateBuilder(args);
    //    var app = builder.Build();

    //    app.UseWebSockets();

    //    app.Map("/ws", async context =>
    //    {
    //        if (!context.WebSockets.IsWebSocketRequest)
    //        {
    //            context.Response.StatusCode = 400;
    //            return;
    //        }

    //        // AcceptWebSocketAsync() принимает WebSocket handshake и возвращает объект WebSocket,
    //        // через который приложение обменивается сообщениями
    //        using var socket = await context.WebSockets.AcceptWebSocketAsync();

    //        // Далее — ReceiveAsync / SendAsync
    //    });

    //    app.Run();
    //}

    // Реализация клиента
    public async Task ClientWs()
    {
        using var client = new ClientWebSocket();

        // ConnectAsync выполняет подключение, включая TLS(для WSS) и WebSocket handshake
        await client.ConnectAsync(
            new Uri("wss://localhost:5001/ws"),
            CancellationToken.None);

        var data = Encoding.UTF8.GetBytes("Hello server");

        // SendAsync / ReceiveAsync отправляют и принимают фреймы
        // Длинное сообщение может состоять из нескольких фрагментов
        await client.SendAsync(
            data,
            WebSocketMessageType.Text,
            endOfMessage: true,
            CancellationToken.None);
    }
}
