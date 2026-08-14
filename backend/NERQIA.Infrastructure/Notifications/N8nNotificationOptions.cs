namespace NERQIA.Infrastructure.Notifications;

public sealed class N8nNotificationOptions
{
    public const string SectionName = "N8n";

    public bool Enabled { get; init; }

    public string? AppointmentWebhookUrl { get; init; }

    public int ReminderHoursAhead { get; init; } = 24;

    public int BatchSize { get; init; } = 25;
}
