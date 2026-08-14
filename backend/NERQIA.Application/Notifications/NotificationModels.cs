namespace NERQIA.Application.Notifications;

public sealed record NotificationDispatchSummary(
    int QueuedReminders,
    int Attempted,
    int Delivered,
    int Failed,
    bool IsConfigured);
