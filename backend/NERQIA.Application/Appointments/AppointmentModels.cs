namespace NERQIA.Application.Appointments;

public sealed record BookingSpecialty(Guid Id, string Name);

public sealed record BookingDoctor(
    Guid Id,
    string FirstName,
    string LastName,
    IReadOnlyCollection<BookingSpecialty> Specialties);

public sealed record AvailabilitySlot(
    Guid Id,
    Guid DoctorId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

public sealed record AppointmentSummary(
    Guid Id,
    string PatientUserId,
    Guid DoctorId,
    string DoctorName,
    string PatientName,
    Guid SpecialtyId,
    string SpecialtyName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status,
    DateTimeOffset? CancelledAt);

public sealed record ReceptionAppointmentSummary(
    Guid Id,
    string PatientUserId,
    string PatientName,
    string PatientEmail,
    string? PatientPhone,
    Guid DoctorId,
    string DoctorName,
    Guid SpecialtyId,
    string SpecialtyName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Status);

public sealed class CreateAvailabilityRequest
{
    public DateTimeOffset StartsAt { get; init; }

    public DateTimeOffset EndsAt { get; init; }
}

public sealed class CreateAppointmentRequest
{
    public Guid DoctorId { get; init; }

    public Guid SpecialtyId { get; init; }

    public Guid AvailabilityId { get; init; }
}

public sealed class RescheduleAppointmentRequest
{
    public Guid DoctorId { get; init; }

    public Guid SpecialtyId { get; init; }

    public Guid AvailabilityId { get; init; }
}

public sealed record AppointmentResult<T>(T? Value, string? ErrorCode)
{
    public bool Succeeded => ErrorCode is null;

    public static AppointmentResult<T> Success(T value) => new(value, null);

    public static AppointmentResult<T> Failure(string errorCode) => new(default, errorCode);
}
