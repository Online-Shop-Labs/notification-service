
namespace CartNova.NotificationService;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "CartNova Notification Service started at: {Time}",
            DateTimeOffset.Now);

        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Notification Service is healthy at: {Time}",
                DateTimeOffset.Now);

            await Task.Delay(
                TimeSpan.FromSeconds(60),
                stoppingToken);
        }
    }
}
