namespace NERQIA.Domain.Entities;

public sealed class Appointment
{
    public Guid Id { get; set; }

    public required string PatientUserId { get; set; }

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public Guid SpecialtyId { get; set; }

    public Specialty Specialty { get; set; } = null!;

    public Guid AvailabilityId { get; set; }

    public DoctorAvailability Availability { get; set; } = null!;

    public DateTimeOffset StartsAt { get; set; }

    public DateTimeOffset EndsAt { get; set; }

    public AppointmentStatus Status { get; set; } = AppointmentStatus.Programada;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    public DateTimeOffset? CheckedInAt { get; set; }

    public DateTimeOffset? ConsultationStartedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public DateTimeOffset? NoShowAt { get; set; }

    public DateTimeOffset? RescheduledAt { get; set; }

    public Consultation? Consultation { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
