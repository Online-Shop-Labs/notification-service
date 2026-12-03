using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using CartNova.NotificationService;
using CartNova.NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

// Register background worker.
builder.Services.AddHostedService<Worker>();

// Register notification service.
builder.Services.AddSingleton<INotificationService, NotificationService>();

// Register API controllers and JSON enum serialization.
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter()
        );
    });

var app = builder.Build();

// Map API controllers.
app.MapControllers();

// Health endpoint for Docker and Kubernetes probes.
app.MapGet("/health", () =>
{
    return Results.Ok(new
    {
        service = "notification-service",
        status = "healthy",
        timestamp = DateTime.UtcNow
    });
});

app.Run();
