using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NERQIA.Application.Notifications;
using NERQIA.Domain.Entities;
using NERQIA.Infrastructure.Data;

namespace NERQIA.Infrastructure.Notifications;

public sealed class NotificationService(
    NerqiaDbContext dbContext,
    IHttpClientFactory httpClientFactory,
    IOptions<N8nNotificationOptions> optionsAccessor,
    TimeProvider timeProvider) : INotificationService
{
    private readonly N8nNotificationOptions options = optionsAccessor.Value;

    public async Task<int> QueueDueRemindersAsync(
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var until = now.AddHours(options.ReminderHoursAhead);
        var candidates = await (
            from appointment in dbContext.Appointments.AsNoTracking()
            join patient in dbContext.Users.AsNoTracking()
                on appointment.PatientUserId equals patient.Id
            join doctorUser in dbContext.Users.AsNoTracking()
                on appointment.Doctor.UserId equals doctorUser.Id
            where appointment.Status == AppointmentStatus.Programada
                && appointment.StartsAt > now
                && appointment.StartsAt <= until
            select new ReminderCandidate(
                appointment.Id,
                appointment.PatientUserId,
                patient.FirstName + " " + patient.LastName,
                patient.PhoneNumber,
                doctorUser.FirstName + " " + doctorUser.LastName,
                appointment.Specialty.Name,
                appointment.StartsAt))
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0) return 0;
        var candidateKeys = candidates
            .Select(candidate => ReminderEventKey(candidate.Id, candidate.StartsAt))
            .ToArray();
        var existingKeys = await dbContext.OutboxMessages
            .AsNoTracking()
            .Where(message => candidateKeys.Contains(message.EventKey))
            .Select(message => message.EventKey)
            .ToListAsync(cancellationToken);
        var existing = existingKeys.ToHashSet(StringComparer.Ordinal);

        foreach (var candidate in candidates)
        {
            var eventKey = ReminderEventKey(candidate.Id, candidate.StartsAt);
            if (existing.Contains(eventKey)) continue;
            dbContext.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.NewGuid(),
                OccurredAt = now,
                Type = "AppointmentReminderDue",
                EventKey = eventKey,
                Payload = JsonSerializer.Serialize(new
                {
                    appointmentId = candidate.Id,
                    candidate.PatientUserId,
                    candidate.PatientName,
                    candidate.PatientPhone,
                    candidate.DoctorName,
                    candidate.SpecialtyName,
                    candidate.StartsAt
                })
            });
        }

        return await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<NotificationDispatchSummary> DispatchPendingAsync(
        CancellationToken cancellationToken = default)
    {
        var queued = await QueueDueRemindersAsync(cancellationToken);
        var webhookIsValid = Uri.TryCreate(
            options.AppointmentWebhookUrl,
            UriKind.Absolute,
            out var webhookUri);
        var configured = options.Enabled
            && webhookIsValid
            && webhookUri!.Scheme is "http" or "https";
        if (!configured || webhookUri is null)
        {
            return new NotificationDispatchSummary(queued, 0, 0, 0, false);
        }

        var pending = await dbContext.OutboxMessages
            .Where(message => message.ProcessedAt == null && message.Attempts < 5)
            .OrderBy(message => message.OccurredAt)
            .Take(options.BatchSize)
            .ToListAsync(cancellationToken);
        var client = httpClientFactory.CreateClient("N8nNotifications");
        var delivered = 0;
        var failed = 0;

        foreach (var message in pending)
        {
            var attemptedAt = timeProvider.GetUtcNow();
            message.Attempts += 1;
            message.LastAttemptAt = attemptedAt;
            try
            {
                using var payload = JsonDocument.Parse(message.Payload);
                using var response = await client.PostAsJsonAsync(
                    webhookUri,
                    new
                    {
                        eventId = message.Id,
                        eventKey = message.EventKey,
                        type = message.Type,
                        occurredAt = message.OccurredAt,
                        payload = payload.RootElement
                    },
                    cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    message.ProcessedAt = attemptedAt;
                    message.LastError = null;
                    delivered += 1;
                }
                else
                {
                    message.LastError = $"n8n respondió HTTP {(int)response.StatusCode}.";
                    failed += 1;
                }
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
            {
                message.LastError = "No fue posible entregar el evento al webhook configurado.";
                failed += 1;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new NotificationDispatchSummary(queued, pending.Count, delivered, failed, true);
    }

    private static string ReminderEventKey(Guid appointmentId, DateTimeOffset startsAt) =>
        $"appointment:{appointmentId}:reminder:{startsAt.UtcDateTime.Ticks}";

    private sealed record ReminderCandidate(
        Guid Id,
        string PatientUserId,
        string PatientName,
        string? PatientPhone,
        string DoctorName,
        string SpecialtyName,
        DateTimeOffset StartsAt);
}
