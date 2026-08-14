namespace NERQIA.Application.Appointments;

public interface IAppointmentService
{
    Task<IReadOnlyCollection<BookingSpecialty>> GetBookingSpecialtiesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<BookingDoctor>> GetDoctorsAsync(Guid specialtyId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AvailabilitySlot>> GetAvailableSlotsAsync(Guid doctorId, DateOnly date, CancellationToken cancellationToken = default);

    Task<AppointmentResult<AppointmentSummary>> BookAsync(string patientUserId, CreateAppointmentRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AppointmentSummary>> GetPatientAppointmentsAsync(string patientUserId, CancellationToken cancellationToken = default);

    Task<AppointmentResult<AppointmentSummary>> CancelAsync(string patientUserId, Guid appointmentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AppointmentSummary>> GetDoctorAgendaAsync(string doctorUserId, DateOnly? date, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AvailabilitySlot>> GetDoctorAvailabilityAsync(string doctorUserId, DateOnly? date, CancellationToken cancellationToken = default);

    Task<AppointmentResult<AvailabilitySlot>> CreateAvailabilityAsync(string doctorUserId, CreateAvailabilityRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ReceptionAppointmentSummary>> GetReceptionAppointmentsAsync(DateOnly? date, string? search, CancellationToken cancellationToken = default);

    Task<AppointmentResult<ReceptionAppointmentSummary>> ReceptionCheckInAsync(Guid appointmentId, CancellationToken cancellationToken = default);

    Task<AppointmentResult<ReceptionAppointmentSummary>> ReceptionMarkNoShowAsync(Guid appointmentId, CancellationToken cancellationToken = default);

    Task<AppointmentResult<ReceptionAppointmentSummary>> ReceptionCancelAsync(Guid appointmentId, CancellationToken cancellationToken = default);

    Task<AppointmentResult<ReceptionAppointmentSummary>> ReceptionRescheduleAsync(Guid appointmentId, RescheduleAppointmentRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ReceptionAppointmentSummary>> GetAdminAppointmentsAsync(DateOnly? date, string? search, CancellationToken cancellationToken = default);
}
