
using System.Text.Json.Serialization;
using CartNova.NotificationService;
using CartNova.NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHostedService<Worker>();

builder.Services.AddSingleton<INotificationService, NotificationService>();

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter());
    });

var app = builder.Build();

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new
{
    service = "notification-service",
    status = "healthy",
    timestamp = DateTime.UtcNow
}));

app.Run();
