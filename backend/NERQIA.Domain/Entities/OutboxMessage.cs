namespace NERQIA.Domain.Entities;

public sealed class OutboxMessage
{
    public Guid Id { get; set; }

    public DateTimeOffset OccurredAt { get; set; }

    public required string Type { get; set; }

    public required string Payload { get; set; }

    public DateTimeOffset? ProcessedAt { get; set; }

    public required string EventKey { get; set; }

    public int Attempts { get; set; }

    public DateTimeOffset? LastAttemptAt { get; set; }

    public string? LastError { get; set; }
}
