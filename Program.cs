
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using CartNova.NotificationService;
using CartNova.NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

// Register the background worker.
builder.Services.AddHostedService<Worker>();

// Register notification business logic.
builder.Services.AddSingleton<INotificationService, NotificationService>();

// Register API controllers and serialize enums as strings.
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()
        );
    });

var app = builder.Build();

app.MapControllers();

// Application health endpoint.
app.MapGet("/health", () =>
    Results.Ok(new
    {
        service = "notification-service",
        status = "healthy",
        timestamp = DateTime.UtcNow
    })
);

app.Run();
