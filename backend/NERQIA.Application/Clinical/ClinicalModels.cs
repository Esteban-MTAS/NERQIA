namespace NERQIA.Application.Clinical;

public sealed class CompleteConsultationRequest
{
    public string Diagnosis { get; init; } = string.Empty;

    public string Observations { get; init; } = string.Empty;

    public string Instructions { get; init; } = string.Empty;
}

public sealed record ClinicalAppointmentState(
    Guid AppointmentId,
    string Status,
    DateTimeOffset? ConsultationStartedAt);

public sealed record ClinicalHistoryItem(
    Guid ConsultationId,
    Guid AppointmentId,
    string PatientName,
    string DoctorName,
    string SpecialtyName,
    DateTimeOffset AppointmentStartsAt,
    string Diagnosis,
    string Observations,
    string Instructions,
    DateTimeOffset CompletedAt);

public sealed record ClinicalResult<T>(T? Value, string? ErrorCode)
{
    public bool Succeeded => ErrorCode is null;

    public static ClinicalResult<T> Success(T value) => new(value, null);

    public static ClinicalResult<T> Failure(string errorCode) => new(default, errorCode);
}
