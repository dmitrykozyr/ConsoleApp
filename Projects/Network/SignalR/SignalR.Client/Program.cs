using Microsoft.AspNetCore.SignalR.Client;

var connection = new HubConnectionBuilder()
    .WithUrl("https://localhost:7111/chat")
    .WithAutomaticReconnect()
    .Build();

connection.On<string, string>(
    "ReceiveMessage",
    (user, message) =>
    {
        Console.WriteLine($"\n{user}: {message}");
        Console.Write("> ");
    });

try
{
    await connection.StartAsync();
    Console.WriteLine("Connected to server!");
}
catch (Exception ex)
{
    Console.WriteLine($"Connection error: {ex.Message}");
    return;
}

Console.WriteLine("Enter your name:");
var username = Console.ReadLine() ?? "User";

Console.WriteLine("Enter messages. Type 'exit' to quit.");

while (true)
{
    Console.Write("> ");
    var message = Console.ReadLine();

    if (message?.ToLower() == "exit")
    {
        break;
    }

    if (string.IsNullOrWhiteSpace(message))
    {
        continue;
    }

    // Указываем метод на сервере, который будет вызываться
    await connection.InvokeAsync("SendToClientsAll", username, message);
}

await connection.DisposeAsync();