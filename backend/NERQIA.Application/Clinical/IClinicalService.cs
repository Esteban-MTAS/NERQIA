namespace NERQIA.Application.Clinical;

public interface IClinicalService
{
    Task<ClinicalResult<ClinicalAppointmentState>> StartConsultationAsync(string doctorUserId, Guid appointmentId, CancellationToken cancellationToken = default);

    Task<ClinicalResult<ClinicalHistoryItem>> CompleteConsultationAsync(string doctorUserId, Guid appointmentId, CompleteConsultationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ClinicalHistoryItem>> GetPatientHistoryAsync(string patientUserId, CancellationToken cancellationToken = default);

    Task<ClinicalResult<IReadOnlyCollection<ClinicalHistoryItem>>> GetDoctorPatientHistoryAsync(string doctorUserId, string patientUserId, CancellationToken cancellationToken = default);
}
