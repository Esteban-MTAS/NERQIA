using Microsoft.EntityFrameworkCore;
using NERQIA.Application.Clinical;
using NERQIA.Domain.Entities;
using NERQIA.Infrastructure.Data;

namespace NERQIA.Infrastructure.Clinical;

public sealed class ClinicalService(
    NerqiaDbContext dbContext,
    TimeProvider timeProvider) : IClinicalService
{
    public async Task<ClinicalResult<ClinicalAppointmentState>> StartConsultationAsync(
        string doctorUserId,
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        var appointment = await dbContext.Appointments.SingleOrDefaultAsync(
            item => item.Id == appointmentId && item.Doctor.UserId == doctorUserId,
            cancellationToken);
        if (appointment is null)
        {
            return ClinicalResult<ClinicalAppointmentState>.Failure("not_found");
        }
        if (appointment.Status != AppointmentStatus.Presente)
        {
            return ClinicalResult<ClinicalAppointmentState>.Failure("invalid_status");
        }

        appointment.Status = AppointmentStatus.EnConsulta;
        appointment.ConsultationStartedAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);

        return ClinicalResult<ClinicalAppointmentState>.Success(new ClinicalAppointmentState(
            appointment.Id,
            "En consulta",
            appointment.ConsultationStartedAt));
    }

    public async Task<ClinicalResult<ClinicalHistoryItem>> CompleteConsultationAsync(
        string doctorUserId,
        Guid appointmentId,
        CompleteConsultationRequest request,
        CancellationToken cancellationToken = default)
    {
        var appointment = await dbContext.Appointments
            .Include(item => item.Consultation)
            .SingleOrDefaultAsync(
                item => item.Id == appointmentId && item.Doctor.UserId == doctorUserId,
                cancellationToken);
        if (appointment is null)
        {
            return ClinicalResult<ClinicalHistoryItem>.Failure("not_found");
        }
        if (appointment.Status != AppointmentStatus.EnConsulta || appointment.Consultation is not null)
        {
            return ClinicalResult<ClinicalHistoryItem>.Failure("invalid_status");
        }

        var now = timeProvider.GetUtcNow();
        var consultation = new Consultation
        {
            Id = Guid.NewGuid(),
            AppointmentId = appointment.Id,
            PatientUserId = appointment.PatientUserId,
            DoctorId = appointment.DoctorId,
            SpecialtyId = appointment.SpecialtyId,
            Diagnosis = request.Diagnosis.Trim(),
            Observations = request.Observations.Trim(),
            Instructions = request.Instructions.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };
        appointment.Status = AppointmentStatus.Completada;
        appointment.CompletedAt = now;
        dbContext.Consultations.Add(consultation);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ClinicalResult<ClinicalHistoryItem>.Failure("invalid_status");
        }
        catch (DbUpdateException)
        {
            return ClinicalResult<ClinicalHistoryItem>.Failure("invalid_status");
        }

        var row = await HistoryRows(consultationId: consultation.Id)
            .SingleAsync(cancellationToken);
        return ClinicalResult<ClinicalHistoryItem>.Success(row.ToHistoryItem());
    }

    public async Task<IReadOnlyCollection<ClinicalHistoryItem>> GetPatientHistoryAsync(
        string patientUserId,
        CancellationToken cancellationToken = default)
    {
        var rows = await HistoryRows(patientUserId: patientUserId)
            .ToListAsync(cancellationToken);
        return rows.Select(item => item.ToHistoryItem()).ToArray();
    }

    public async Task<ClinicalResult<IReadOnlyCollection<ClinicalHistoryItem>>> GetDoctorPatientHistoryAsync(
        string doctorUserId,
        string patientUserId,
        CancellationToken cancellationToken = default)
    {
        var relationshipExists = await dbContext.Appointments.AnyAsync(
            appointment => appointment.Doctor.UserId == doctorUserId
                && appointment.PatientUserId == patientUserId
                && (appointment.Status == AppointmentStatus.Presente
                    || appointment.Status == AppointmentStatus.EnConsulta
                    || appointment.Status == AppointmentStatus.Completada),
            cancellationToken);
        if (!relationshipExists)
        {
            return ClinicalResult<IReadOnlyCollection<ClinicalHistoryItem>>.Failure("forbidden");
        }

        var rows = await HistoryRows(patientUserId: patientUserId)
            .ToListAsync(cancellationToken);
        var history = rows.Select(item => item.ToHistoryItem()).ToArray();
        return ClinicalResult<IReadOnlyCollection<ClinicalHistoryItem>>.Success(history);
    }

    private IQueryable<HistoryRow> HistoryRows(
        Guid? consultationId = null,
        string? patientUserId = null)
    {
        var consultations = dbContext.Consultations.AsNoTracking();
        if (consultationId is not null)
        {
            consultations = consultations.Where(item => item.Id == consultationId.Value);
        }
        if (!string.IsNullOrWhiteSpace(patientUserId))
        {
            consultations = consultations.Where(item => item.PatientUserId == patientUserId);
        }

        return
        from consultation in consultations
        join patient in dbContext.Users.AsNoTracking()
            on consultation.PatientUserId equals patient.Id
        join doctor in dbContext.Doctors.AsNoTracking()
            on consultation.DoctorId equals doctor.Id
        join doctorUser in dbContext.Users.AsNoTracking()
            on doctor.UserId equals doctorUser.Id
        join specialty in dbContext.Specialties.AsNoTracking()
            on consultation.SpecialtyId equals specialty.Id
        orderby consultation.Appointment.CompletedAt descending
        select new HistoryRow(
            consultation.Id,
            consultation.AppointmentId,
            consultation.PatientUserId,
            patient.FirstName + " " + patient.LastName,
            doctorUser.FirstName + " " + doctorUser.LastName,
            specialty.Name,
            consultation.Appointment.StartsAt,
            consultation.Diagnosis,
            consultation.Observations,
            consultation.Instructions,
            consultation.Appointment.CompletedAt!.Value);
    }

    private sealed record HistoryRow(
        Guid ConsultationId,
        Guid AppointmentId,
        string PatientUserId,
        string PatientName,
        string DoctorName,
        string SpecialtyName,
        DateTimeOffset AppointmentStartsAt,
        string Diagnosis,
        string Observations,
        string Instructions,
        DateTimeOffset CompletedAt)
    {
        public ClinicalHistoryItem ToHistoryItem() => new(
            ConsultationId,
            AppointmentId,
            PatientName,
            DoctorName,
            SpecialtyName,
            AppointmentStartsAt,
            Diagnosis,
            Observations,
            Instructions,
            CompletedAt);
    }
}
