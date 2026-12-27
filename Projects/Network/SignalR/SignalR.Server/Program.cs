using SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR();


var app = builder.Build();

app.MapControllers();

// Регистрируем endpoint для SignalR
// Теперь Hub доступен по адресу https://localhost:7111/chat - посмотреть в launchSettings.json
app.MapHub<ChatHub>("/chat");

app.Run();
