using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NERQIA.Application.Notifications;

namespace NERQIA.Infrastructure.Notifications;

public sealed class NotificationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<INotificationService>();
                var result = await service.DispatchPendingAsync(stoppingToken);
                logger.LogInformation(
                    "Notification outbox processed. Attempted: {Attempted}; delivered: {Delivered}; failed: {Failed}.",
                    result.Attempted,
                    result.Delivered,
                    result.Failed);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Notification outbox processing failed without affecting appointments.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
