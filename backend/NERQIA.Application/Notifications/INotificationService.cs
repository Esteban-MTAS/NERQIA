namespace NERQIA.Application.Notifications;

public interface INotificationService
{
    Task<int> QueueDueRemindersAsync(CancellationToken cancellationToken = default);

    Task<NotificationDispatchSummary> DispatchPendingAsync(CancellationToken cancellationToken = default);
}
