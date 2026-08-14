namespace NERQIA.Domain.Entities;

public sealed class Consultation
{
    public Guid Id { get; set; }

    public Guid AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;

    public required string PatientUserId { get; set; }

    public Guid DoctorId { get; set; }

    public Guid SpecialtyId { get; set; }

    public required string Diagnosis { get; set; }

    public required string Observations { get; set; }

    public required string Instructions { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
