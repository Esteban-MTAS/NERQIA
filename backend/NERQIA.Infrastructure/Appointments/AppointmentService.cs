using System.Collections.Concurrent;
using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using NERQIA.Application.Appointments;
using NERQIA.Domain.Entities;
using NERQIA.Infrastructure.Data;

namespace NERQIA.Infrastructure.Appointments;

public sealed class AppointmentService(
    NerqiaDbContext dbContext,
    TimeProvider timeProvider) : IAppointmentService
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> SlotLocks = new();

    public async Task<IReadOnlyCollection<BookingSpecialty>> GetBookingSpecialtiesAsync(
        CancellationToken cancellationToken = default) =>
        await dbContext.Specialties
            .AsNoTracking()
            .Where(specialty => specialty.IsActive
                && specialty.DoctorSpecialties.Any(link => link.Doctor.IsActive))
            .OrderBy(specialty => specialty.Name)
            .Select(specialty => new BookingSpecialty(specialty.Id, specialty.Name))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyCollection<BookingDoctor>> GetDoctorsAsync(
        Guid specialtyId,
        CancellationToken cancellationToken = default) =>
        await (
            from doctor in dbContext.Doctors.AsNoTracking()
            join user in dbContext.Users.AsNoTracking() on doctor.UserId equals user.Id
            where doctor.IsActive
                && doctor.DoctorSpecialties.Any(link =>
                    link.SpecialtyId == specialtyId && link.Specialty.IsActive)
            orderby user.FirstName, user.LastName
            select new BookingDoctor(
                doctor.Id,
                user.FirstName,
                user.LastName,
                doctor.DoctorSpecialties
                    .Where(link => link.Specialty.IsActive)
                    .OrderBy(link => link.Specialty.Name)
                    .Select(link => new BookingSpecialty(link.SpecialtyId, link.Specialty.Name))
                    .ToArray()))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyCollection<AvailabilitySlot>> GetAvailableSlotsAsync(
        Guid doctorId,
        DateOnly date,
        CancellationToken cancellationToken = default)
    {
        var (from, to) = GetDateRange(date);
        var now = timeProvider.GetUtcNow();

        return await dbContext.DoctorAvailabilities
            .AsNoTracking()
            .Where(slot => slot.DoctorId == doctorId
                && slot.Doctor.IsActive
                && slot.IsActive
                && slot.StartsAt >= from
                && slot.StartsAt < to
                && slot.StartsAt > now
                && !slot.Appointments.Any(appointment =>
                    appointment.Status == AppointmentStatus.Programada
                    || appointment.Status == AppointmentStatus.Presente
                    || appointment.Status == AppointmentStatus.EnConsulta))
            .OrderBy(slot => slot.StartsAt)
            .Select(slot => new AvailabilitySlot(
                slot.Id,
                slot.DoctorId,
                slot.StartsAt,
                slot.EndsAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<AppointmentResult<AppointmentSummary>> BookAsync(
        string patientUserId,
        CreateAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var lockKey = $"{request.DoctorId:N}:{request.AvailabilityId:N}";
        var slotLock = SlotLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));
        await slotLock.WaitAsync(cancellationToken);

        try
        {
            await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
            var slot = await dbContext.DoctorAvailabilities
                .Include(item => item.Doctor)
                .SingleOrDefaultAsync(item => item.Id == request.AvailabilityId, cancellationToken);
            var now = timeProvider.GetUtcNow();

            if (slot is null
                || slot.DoctorId != request.DoctorId
                || !slot.IsActive
                || !slot.Doctor.IsActive)
            {
                return AppointmentResult<AppointmentSummary>.Failure("slot_not_found");
            }

            if (slot.StartsAt <= now)
            {
                return AppointmentResult<AppointmentSummary>.Failure("past_slot");
            }

            var specialtyIsValid = await dbContext.DoctorSpecialties.AnyAsync(
                link => link.DoctorId == request.DoctorId
                    && link.SpecialtyId == request.SpecialtyId
                    && link.Specialty.IsActive,
                cancellationToken);
            if (!specialtyIsValid)
            {
                return AppointmentResult<AppointmentSummary>.Failure("invalid_specialty");
            }

            var notificationData = await GetNotificationDataAsync(
                patientUserId,
                request.DoctorId,
                request.SpecialtyId,
                cancellationToken);

            var occupied = await dbContext.Appointments.AnyAsync(
                appointment => appointment.DoctorId == request.DoctorId
                    && appointment.StartsAt == slot.StartsAt
                    && (appointment.Status == AppointmentStatus.Programada
                        || appointment.Status == AppointmentStatus.Presente
                        || appointment.Status == AppointmentStatus.EnConsulta),
                cancellationToken);
            if (occupied)
            {
                return AppointmentResult<AppointmentSummary>.Failure("slot_occupied");
            }

            var appointment = new Appointment
            {
                Id = Guid.NewGuid(),
                PatientUserId = patientUserId,
                DoctorId = request.DoctorId,
                SpecialtyId = request.SpecialtyId,
                AvailabilityId = slot.Id,
                StartsAt = slot.StartsAt,
                EndsAt = slot.EndsAt,
                Status = AppointmentStatus.Programada,
                CreatedAt = now
            };
            dbContext.Appointments.Add(appointment);
            dbContext.OutboxMessages.Add(CreateOutboxMessage(
                "AppointmentCreated",
                $"appointment:{appointment.Id}:created",
                now,
                new
                {
                    appointmentId = appointment.Id,
                    appointment.PatientUserId,
                    appointment.DoctorId,
                    appointment.SpecialtyId,
                    appointment.StartsAt,
                    notificationData.PatientName,
                    notificationData.PatientPhone,
                    notificationData.DoctorName,
                    notificationData.SpecialtyName
                }));

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return AppointmentResult<AppointmentSummary>.Failure("slot_occupied");
            }

            return AppointmentResult<AppointmentSummary>.Success(
                (await GetAppointmentAsync(appointment.Id, cancellationToken))!);
        }
        finally
        {
            slotLock.Release();
            if (slotLock.CurrentCount == 1)
            {
                SlotLocks.TryRemove(new KeyValuePair<string, SemaphoreSlim>(lockKey, slotLock));
            }
        }
    }

    public async Task<IReadOnlyCollection<AppointmentSummary>> GetPatientAppointmentsAsync(
        string patientUserId,
        CancellationToken cancellationToken = default) =>
        await MaterializeAppointmentsAsync(
            AppointmentRows(patientUserId: patientUserId),
            cancellationToken);

    public async Task<AppointmentResult<AppointmentSummary>> CancelAsync(
        string patientUserId,
        Guid appointmentId,
        CancellationToken cancellationToken = default) =>
        await CancelAppointmentAsync(appointmentId, patientUserId, cancellationToken);

    private async Task<AppointmentResult<AppointmentSummary>> CancelAppointmentAsync(
        Guid appointmentId,
        string? patientUserId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        var appointment = await dbContext.Appointments.SingleOrDefaultAsync(
            item => item.Id == appointmentId
                && (patientUserId == null || item.PatientUserId == patientUserId),
            cancellationToken);
        if (appointment is null)
        {
            return AppointmentResult<AppointmentSummary>.Failure("not_found");
        }

        if (appointment.Status != AppointmentStatus.Programada)
        {
            return AppointmentResult<AppointmentSummary>.Failure("invalid_status");
        }

        var cancelledAt = timeProvider.GetUtcNow();
        var notificationData = await GetNotificationDataAsync(
            appointment.PatientUserId,
            appointment.DoctorId,
            appointment.SpecialtyId,
            cancellationToken);
        appointment.Status = AppointmentStatus.Cancelada;
        appointment.CancelledAt = cancelledAt;
        dbContext.OutboxMessages.Add(CreateOutboxMessage(
            "AppointmentCancelled",
            $"appointment:{appointment.Id}:cancelled",
            cancelledAt,
            new
            {
                appointmentId = appointment.Id,
                appointment.PatientUserId,
                appointment.DoctorId,
                appointment.SpecialtyId,
                appointment.StartsAt,
                cancelledAt,
                notificationData.PatientName,
                notificationData.PatientPhone,
                notificationData.DoctorName,
                notificationData.SpecialtyName
            }));

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return AppointmentResult<AppointmentSummary>.Success(
            (await GetAppointmentAsync(appointment.Id, cancellationToken))!);
    }

    public async Task<IReadOnlyCollection<AppointmentSummary>> GetDoctorAgendaAsync(
        string doctorUserId,
        DateOnly? date,
        CancellationToken cancellationToken = default)
    {
        DateTimeOffset? from = null;
        DateTimeOffset? to = null;
        if (date is not null)
        {
            (from, to) = GetDateRange(date.Value);
        }

        return await MaterializeAppointmentsAsync(
            AppointmentRows(doctorUserId: doctorUserId, from: from, to: to),
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<AvailabilitySlot>> GetDoctorAvailabilityAsync(
        string doctorUserId,
        DateOnly? date,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.DoctorAvailabilities
            .AsNoTracking()
            .Where(slot => slot.Doctor.UserId == doctorUserId && slot.IsActive);
        if (date is not null)
        {
            var (from, to) = GetDateRange(date.Value);
            query = query.Where(slot => slot.StartsAt >= from && slot.StartsAt < to);
        }

        return await query
            .OrderBy(slot => slot.StartsAt)
            .Select(slot => new AvailabilitySlot(slot.Id, slot.DoctorId, slot.StartsAt, slot.EndsAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<AppointmentResult<AvailabilitySlot>> CreateAvailabilityAsync(
        string doctorUserId,
        CreateAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        if (request.StartsAt <= now)
        {
            return AppointmentResult<AvailabilitySlot>.Failure("past_slot");
        }

        if (request.EndsAt <= request.StartsAt)
        {
            return AppointmentResult<AvailabilitySlot>.Failure("invalid_range");
        }

        var doctor = await dbContext.Doctors.SingleOrDefaultAsync(
            item => item.UserId == doctorUserId && item.IsActive,
            cancellationToken);
        if (doctor is null)
        {
            return AppointmentResult<AvailabilitySlot>.Failure("doctor_not_found");
        }

        await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
        var overlaps = await dbContext.DoctorAvailabilities.AnyAsync(
            slot => slot.DoctorId == doctor.Id
                && slot.IsActive
                && slot.StartsAt < request.EndsAt
                && request.StartsAt < slot.EndsAt,
            cancellationToken);
        if (overlaps)
        {
            return AppointmentResult<AvailabilitySlot>.Failure("overlapping_slot");
        }

        var availability = new DoctorAvailability
        {
            Id = Guid.NewGuid(),
            DoctorId = doctor.Id,
            StartsAt = request.StartsAt,
            EndsAt = request.EndsAt,
            IsActive = true
        };
        dbContext.DoctorAvailabilities.Add(availability);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return AppointmentResult<AvailabilitySlot>.Failure("overlapping_slot");
        }

        return AppointmentResult<AvailabilitySlot>.Success(new AvailabilitySlot(
            availability.Id,
            availability.DoctorId,
            availability.StartsAt,
            availability.EndsAt));
    }

    public async Task<IReadOnlyCollection<ReceptionAppointmentSummary>> GetReceptionAppointmentsAsync(
        DateOnly? date,
        string? search,
        CancellationToken cancellationToken = default) =>
        await MaterializeReceptionAppointmentsAsync(
            ReceptionRows(date, search),
            cancellationToken);

    public async Task<IReadOnlyCollection<ReceptionAppointmentSummary>> GetAdminAppointmentsAsync(
        DateOnly? date,
        string? search,
        CancellationToken cancellationToken = default) =>
        await MaterializeReceptionAppointmentsAsync(
            ReceptionRows(date, search),
            cancellationToken);

    public async Task<AppointmentResult<ReceptionAppointmentSummary>> ReceptionCheckInAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        var appointment = await dbContext.Appointments.SingleOrDefaultAsync(
            item => item.Id == appointmentId,
            cancellationToken);
        if (appointment is null)
        {
            return AppointmentResult<ReceptionAppointmentSummary>.Failure("not_found");
        }

        if (appointment.Status != AppointmentStatus.Programada)
        {
            return AppointmentResult<ReceptionAppointmentSummary>.Failure("invalid_status");
        }

        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var (from, to) = GetDateRange(today);
        if (appointment.StartsAt < from || appointment.StartsAt >= to)
        {
            return AppointmentResult<ReceptionAppointmentSummary>.Failure("not_today");
        }

        appointment.Status = AppointmentStatus.Presente;
        appointment.CheckedInAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
        return AppointmentResult<ReceptionAppointmentSummary>.Success(
            (await GetReceptionAppointmentAsync(appointment.Id, cancellationToken))!);
    }

    public async Task<AppointmentResult<ReceptionAppointmentSummary>> ReceptionMarkNoShowAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        var appointment = await dbContext.Appointments.SingleOrDefaultAsync(
            item => item.Id == appointmentId,
            cancellationToken);
        if (appointment is null)
        {
            return AppointmentResult<ReceptionAppointmentSummary>.Failure("not_found");
        }

        var now = timeProvider.GetUtcNow();
        if (appointment.Status != AppointmentStatus.Programada || appointment.StartsAt > now)
        {
            return AppointmentResult<ReceptionAppointmentSummary>.Failure("invalid_status");
        }

        appointment.Status = AppointmentStatus.NoAsistio;
        appointment.NoShowAt = now;
        await dbContext.SaveChangesAsync(cancellationToken);
        return AppointmentResult<ReceptionAppointmentSummary>.Success(
            (await GetReceptionAppointmentAsync(appointment.Id, cancellationToken))!);
    }

    public async Task<AppointmentResult<ReceptionAppointmentSummary>> ReceptionCancelAsync(
        Guid appointmentId,
        CancellationToken cancellationToken = default)
    {
        var result = await CancelAppointmentAsync(appointmentId, null, cancellationToken);
        if (!result.Succeeded)
        {
            return AppointmentResult<ReceptionAppointmentSummary>.Failure(result.ErrorCode!);
        }

        return AppointmentResult<ReceptionAppointmentSummary>.Success(
            (await GetReceptionAppointmentAsync(appointmentId, cancellationToken))!);
    }

    public async Task<AppointmentResult<ReceptionAppointmentSummary>> ReceptionRescheduleAsync(
        Guid appointmentId,
        RescheduleAppointmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var lockKey = $"{request.DoctorId:N}:{request.AvailabilityId:N}";
        var slotLock = SlotLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1));
        await slotLock.WaitAsync(cancellationToken);
        try
        {
            await using var transaction = await BeginSerializableTransactionAsync(cancellationToken);
            var appointment = await dbContext.Appointments.SingleOrDefaultAsync(
                item => item.Id == appointmentId,
                cancellationToken);
            if (appointment is null)
            {
                return AppointmentResult<ReceptionAppointmentSummary>.Failure("not_found");
            }
            if (appointment.Status != AppointmentStatus.Programada)
            {
                return AppointmentResult<ReceptionAppointmentSummary>.Failure("invalid_status");
            }

            var slot = await dbContext.DoctorAvailabilities
                .Include(item => item.Doctor)
                .SingleOrDefaultAsync(item => item.Id == request.AvailabilityId, cancellationToken);
            var now = timeProvider.GetUtcNow();
            if (slot is null
                || slot.DoctorId != request.DoctorId
                || !slot.IsActive
                || !slot.Doctor.IsActive)
            {
                return AppointmentResult<ReceptionAppointmentSummary>.Failure("slot_not_found");
            }
            if (slot.StartsAt <= now)
            {
                return AppointmentResult<ReceptionAppointmentSummary>.Failure("past_slot");
            }

            var specialtyIsValid = await dbContext.DoctorSpecialties.AnyAsync(
                link => link.DoctorId == request.DoctorId
                    && link.SpecialtyId == request.SpecialtyId
                    && link.Specialty.IsActive,
                cancellationToken);
            if (!specialtyIsValid)
            {
                return AppointmentResult<ReceptionAppointmentSummary>.Failure("invalid_specialty");
            }

            var occupied = await dbContext.Appointments.AnyAsync(
                item => item.Id != appointment.Id
                    && item.DoctorId == request.DoctorId
                    && item.StartsAt == slot.StartsAt
                    && (item.Status == AppointmentStatus.Programada
                        || item.Status == AppointmentStatus.Presente
                        || item.Status == AppointmentStatus.EnConsulta),
                cancellationToken);
            if (occupied)
            {
                return AppointmentResult<ReceptionAppointmentSummary>.Failure("slot_occupied");
            }

            appointment.DoctorId = request.DoctorId;
            appointment.SpecialtyId = request.SpecialtyId;
            appointment.AvailabilityId = request.AvailabilityId;
            appointment.StartsAt = slot.StartsAt;
            appointment.EndsAt = slot.EndsAt;
            appointment.RescheduledAt = now;
            var notificationData = await GetNotificationDataAsync(
                appointment.PatientUserId,
                appointment.DoctorId,
                appointment.SpecialtyId,
                cancellationToken);
            dbContext.OutboxMessages.Add(CreateOutboxMessage(
                "AppointmentRescheduled",
                $"appointment:{appointment.Id}:rescheduled:{Guid.NewGuid():N}",
                now,
                new
                {
                    appointmentId = appointment.Id,
                    appointment.PatientUserId,
                    appointment.DoctorId,
                    appointment.SpecialtyId,
                    appointment.StartsAt,
                    rescheduledAt = now,
                    notificationData.PatientName,
                    notificationData.PatientPhone,
                    notificationData.DoctorName,
                    notificationData.SpecialtyName
                }));

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                if (transaction is not null)
                {
                    await transaction.CommitAsync(cancellationToken);
                }
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                return AppointmentResult<ReceptionAppointmentSummary>.Failure("slot_occupied");
            }

            return AppointmentResult<ReceptionAppointmentSummary>.Success(
                (await GetReceptionAppointmentAsync(appointment.Id, cancellationToken))!);
        }
        finally
        {
            slotLock.Release();
            if (slotLock.CurrentCount == 1)
            {
                SlotLocks.TryRemove(new KeyValuePair<string, SemaphoreSlim>(lockKey, slotLock));
            }
        }
    }

    private IQueryable<ReceptionAppointmentRow> ReceptionRows(
        DateOnly? date,
        string? search,
        Guid? appointmentId = null)
    {
        var appointments = dbContext.Appointments.AsNoTracking();
        if (appointmentId is not null)
        {
            appointments = appointments.Where(appointment => appointment.Id == appointmentId);
        }
        if (date is not null)
        {
            var (from, to) = GetDateRange(date.Value);
            appointments = appointments.Where(appointment =>
                appointment.StartsAt >= from && appointment.StartsAt < to);
        }

        var normalizedSearch = search?.Trim();
        var query =
            from appointment in appointments
            join doctorUser in dbContext.Users.AsNoTracking()
                on appointment.Doctor.UserId equals doctorUser.Id
            join patientUser in dbContext.Users.AsNoTracking()
                on appointment.PatientUserId equals patientUser.Id
            select new { Appointment = appointment, DoctorUser = doctorUser, PatientUser = patientUser };

        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            var searchedAppointmentId = Guid.TryParse(normalizedSearch, out var parsedId)
                ? parsedId
                : (Guid?)null;
            query = query.Where(item =>
                (item.PatientUser.FirstName + " " + item.PatientUser.LastName).Contains(normalizedSearch)
                || item.PatientUser.Email!.Contains(normalizedSearch)
                || (item.DoctorUser.FirstName + " " + item.DoctorUser.LastName).Contains(normalizedSearch)
                || item.Appointment.Specialty.Name.Contains(normalizedSearch)
                || (searchedAppointmentId.HasValue && item.Appointment.Id == searchedAppointmentId.Value));
        }

        return query
            .OrderBy(item => item.Appointment.StartsAt)
            .Select(item => new ReceptionAppointmentRow(
                item.Appointment.Id,
                item.Appointment.PatientUserId,
                item.PatientUser.FirstName + " " + item.PatientUser.LastName,
                item.PatientUser.Email!,
                item.PatientUser.PhoneNumber,
                item.Appointment.DoctorId,
                item.DoctorUser.FirstName + " " + item.DoctorUser.LastName,
                item.Appointment.SpecialtyId,
                item.Appointment.Specialty.Name,
                item.Appointment.StartsAt,
                item.Appointment.EndsAt,
                item.Appointment.Status));
    }

    private async Task<ReceptionAppointmentSummary?> GetReceptionAppointmentAsync(
        Guid appointmentId,
        CancellationToken cancellationToken) =>
        (await MaterializeReceptionAppointmentsAsync(
            ReceptionRows(null, null, appointmentId),
            cancellationToken)).SingleOrDefault();

    private static async Task<IReadOnlyCollection<ReceptionAppointmentSummary>> MaterializeReceptionAppointmentsAsync(
        IQueryable<ReceptionAppointmentRow> query,
        CancellationToken cancellationToken)
    {
        var rows = await query.ToListAsync(cancellationToken);
        return rows.Select(row => new ReceptionAppointmentSummary(
            row.Id,
            row.PatientUserId,
            row.PatientName,
            row.PatientEmail,
            row.PatientPhone,
            row.DoctorId,
            row.DoctorName,
            row.SpecialtyId,
            row.SpecialtyName,
            row.StartsAt,
            row.EndsAt,
            ToDisplayStatus(row.Status))).ToArray();
    }

    private IQueryable<AppointmentRow> AppointmentRows(
        Guid? appointmentId = null,
        string? patientUserId = null,
        string? doctorUserId = null,
        DateTimeOffset? from = null,
        DateTimeOffset? to = null)
    {
        var appointments = dbContext.Appointments.AsNoTracking();
        if (appointmentId is not null)
        {
            appointments = appointments.Where(appointment => appointment.Id == appointmentId);
        }
        if (patientUserId is not null)
        {
            appointments = appointments.Where(appointment => appointment.PatientUserId == patientUserId);
        }
        if (doctorUserId is not null)
        {
            appointments = appointments.Where(appointment => appointment.Doctor.UserId == doctorUserId);
        }
        if (from is not null && to is not null)
        {
            appointments = appointments.Where(appointment =>
                appointment.StartsAt >= from && appointment.StartsAt < to);
        }

        return
        from appointment in appointments
        join doctorUser in dbContext.Users.AsNoTracking()
            on appointment.Doctor.UserId equals doctorUser.Id
        join patientUser in dbContext.Users.AsNoTracking()
            on appointment.PatientUserId equals patientUser.Id
        orderby appointment.StartsAt descending
        select new AppointmentRow(
            appointment.Id,
            appointment.PatientUserId,
            appointment.Doctor.UserId,
            appointment.DoctorId,
            doctorUser.FirstName + " " + doctorUser.LastName,
            patientUser.FirstName + " " + patientUser.LastName,
            appointment.SpecialtyId,
            appointment.Specialty.Name,
            appointment.StartsAt,
            appointment.EndsAt,
            appointment.Status,
            appointment.CancelledAt);
    }

    private async Task<AppointmentSummary?> GetAppointmentAsync(
        Guid appointmentId,
        CancellationToken cancellationToken) =>
        (await MaterializeAppointmentsAsync(
            AppointmentRows(appointmentId: appointmentId),
            cancellationToken)).SingleOrDefault();

    private static async Task<IReadOnlyCollection<AppointmentSummary>> MaterializeAppointmentsAsync(
        IQueryable<AppointmentRow> query,
        CancellationToken cancellationToken)
    {
        var rows = await query.ToListAsync(cancellationToken);
        return rows.Select(row => new AppointmentSummary(
            row.Id,
            row.PatientUserId,
            row.DoctorId,
            row.DoctorName,
            row.PatientName,
            row.SpecialtyId,
            row.SpecialtyName,
            row.StartsAt,
            row.EndsAt,
            ToDisplayStatus(row.Status),
            row.CancelledAt)).ToArray();
    }

    private (DateTimeOffset From, DateTimeOffset To) GetDateRange(DateOnly date)
    {
        var localDateTime = DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        var offset = timeProvider.LocalTimeZone.GetUtcOffset(localDateTime);
        var from = new DateTimeOffset(localDateTime, offset);
        return (from, from.AddDays(1));
    }

    private async Task<IDbContextTransaction?> BeginSerializableTransactionAsync(
        CancellationToken cancellationToken) =>
        dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    private static OutboxMessage CreateOutboxMessage(
        string type,
        string eventKey,
        DateTimeOffset occurredAt,
        object payload) => new()
        {
            Id = Guid.NewGuid(),
            OccurredAt = occurredAt,
            Type = type,
            EventKey = eventKey,
            Payload = JsonSerializer.Serialize(payload)
        };

    private async Task<NotificationData> GetNotificationDataAsync(
        string patientUserId,
        Guid doctorId,
        Guid specialtyId,
        CancellationToken cancellationToken) =>
        await (
            from patient in dbContext.Users.AsNoTracking()
            from doctor in dbContext.Doctors.AsNoTracking()
                .Where(item => item.Id == doctorId)
            join doctorUser in dbContext.Users.AsNoTracking()
                on doctor.UserId equals doctorUser.Id
            from specialty in dbContext.Specialties.AsNoTracking()
                .Where(item => item.Id == specialtyId)
            where patient.Id == patientUserId
            select new NotificationData(
                patient.FirstName + " " + patient.LastName,
                patient.PhoneNumber,
                doctorUser.FirstName + " " + doctorUser.LastName,
                specialty.Name))
            .SingleAsync(cancellationToken);

    private static string ToDisplayStatus(AppointmentStatus status) => status switch
    {
        AppointmentStatus.EnConsulta => "En consulta",
        AppointmentStatus.NoAsistio => "No asistió",
        _ => status.ToString()
    };

    private sealed record AppointmentRow(
        Guid Id,
        string PatientUserId,
        string DoctorUserId,
        Guid DoctorId,
        string DoctorName,
        string PatientName,
        Guid SpecialtyId,
        string SpecialtyName,
        DateTimeOffset StartsAt,
        DateTimeOffset EndsAt,
        AppointmentStatus Status,
        DateTimeOffset? CancelledAt);

    private sealed record ReceptionAppointmentRow(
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
        AppointmentStatus Status);

    private sealed record NotificationData(
        string PatientName,
        string? PatientPhone,
        string DoctorName,
        string SpecialtyName);
}
