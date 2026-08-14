using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using NERQIA.Application.Appointments;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Api.Appointments;

public static class AppointmentEndpoints
{
    public static IEndpointRouteBuilder MapAppointmentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var patient = endpoints.MapGroup("/api/patient")
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Paciente));

        var booking = patient.MapGroup("/booking").WithTags("Patient booking");
        booking.MapGet("/specialties", async (
                IAppointmentService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetBookingSpecialtiesAsync(cancellationToken)))
            .Produces<IReadOnlyCollection<BookingSpecialty>>();
        booking.MapGet("/doctors", async (
                Guid specialtyId,
                IAppointmentService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetDoctorsAsync(specialtyId, cancellationToken)))
            .Produces<IReadOnlyCollection<BookingDoctor>>();
        booking.MapGet("/availability", async (
                Guid doctorId,
                DateOnly date,
                IAppointmentService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetAvailableSlotsAsync(doctorId, date, cancellationToken)))
            .Produces<IReadOnlyCollection<AvailabilitySlot>>();

        var patientAppointments = patient.MapGroup("/appointments").WithTags("Patient appointments");
        patientAppointments.MapGet("/", GetPatientAppointmentsAsync)
            .Produces<IReadOnlyCollection<AppointmentSummary>>();
        patientAppointments.MapPost("/", BookAsync)
            .Produces<AppointmentSummary>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        patientAppointments.MapPatch("/{appointmentId:guid}/cancel", CancelAsync)
            .Produces<AppointmentSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var doctor = endpoints.MapGroup("/api/doctor")
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Medico));
        doctor.MapGet("/agenda", GetDoctorAgendaAsync)
            .WithTags("Doctor agenda")
            .Produces<IReadOnlyCollection<AppointmentSummary>>();
        doctor.MapGet("/availability", GetDoctorAvailabilityAsync)
            .WithTags("Doctor availability")
            .Produces<IReadOnlyCollection<AvailabilitySlot>>();
        doctor.MapPost("/availability", CreateAvailabilityAsync)
            .WithTags("Doctor availability")
            .Produces<AvailabilitySlot>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        var reception = endpoints.MapGroup("/api/reception/appointments")
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Recepcionista))
            .WithTags("Reception appointments");
        reception.MapGet("/", GetReceptionAppointmentsAsync)
            .Produces<IReadOnlyCollection<ReceptionAppointmentSummary>>();
        reception.MapPatch("/{appointmentId:guid}/check-in", ReceptionCheckInAsync)
            .Produces<ReceptionAppointmentSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var receptionBooking = endpoints.MapGroup("/api/reception/booking")
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Recepcionista))
            .WithTags("Reception rescheduling");
        receptionBooking.MapGet("/specialties", async (
                IAppointmentService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetBookingSpecialtiesAsync(cancellationToken)))
            .Produces<IReadOnlyCollection<BookingSpecialty>>();
        receptionBooking.MapGet("/doctors", async (
                Guid specialtyId,
                IAppointmentService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetDoctorsAsync(specialtyId, cancellationToken)))
            .Produces<IReadOnlyCollection<BookingDoctor>>();
        receptionBooking.MapGet("/availability", async (
                Guid doctorId,
                DateOnly date,
                IAppointmentService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetAvailableSlotsAsync(doctorId, date, cancellationToken)))
            .Produces<IReadOnlyCollection<AvailabilitySlot>>();
        reception.MapPatch("/{appointmentId:guid}/no-show", ReceptionMarkNoShowAsync)
            .Produces<ReceptionAppointmentSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        reception.MapPatch("/{appointmentId:guid}/cancel", ReceptionCancelAsync)
            .Produces<ReceptionAppointmentSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        reception.MapPatch("/{appointmentId:guid}/reschedule", ReceptionRescheduleAsync)
            .Produces<ReceptionAppointmentSummary>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        endpoints.MapGet("/api/admin/appointments", GetAdminAppointmentsAsync)
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Administrador))
            .WithTags("Administration")
            .Produces<IReadOnlyCollection<ReceptionAppointmentSummary>>();
        endpoints.MapPatch("/api/admin/appointments/{appointmentId:guid}/cancel", ReceptionCancelAsync)
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Administrador))
            .WithTags("Administration")
            .Produces<ReceptionAppointmentSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }

    private static async Task<IResult> GetPatientAppointmentsAsync(
        ClaimsPrincipal principal,
        IAppointmentService service,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        return userId is null
            ? Results.Unauthorized()
            : Results.Ok(await service.GetPatientAppointmentsAsync(userId, cancellationToken));
    }

    private static async Task<IResult> BookAsync(
        ClaimsPrincipal principal,
        CreateAppointmentRequest request,
        IAppointmentService service,
        CancellationToken cancellationToken)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var userId = GetUserId(principal);
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var result = await service.BookAsync(userId, request, cancellationToken);
        return result.Succeeded
            ? Results.Created($"/api/patient/appointments/{result.Value!.Id}", result.Value)
            : BookingProblem(result.ErrorCode!);
    }

    private static async Task<IResult> CancelAsync(
        ClaimsPrincipal principal,
        Guid appointmentId,
        IAppointmentService service,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var result = await service.CancelAsync(userId, appointmentId, cancellationToken);
        return result.Succeeded
            ? Results.Ok(result.Value)
            : result.ErrorCode == "not_found"
                ? Results.NotFound()
                : Results.Problem(
                    title: "La cita no se puede cancelar.",
                    detail: "Solo las citas programadas pueden cancelarse.",
                    statusCode: StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> GetDoctorAgendaAsync(
        ClaimsPrincipal principal,
        DateOnly? date,
        IAppointmentService service,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        return userId is null
            ? Results.Unauthorized()
            : Results.Ok(await service.GetDoctorAgendaAsync(userId, date, cancellationToken));
    }

    private static async Task<IResult> GetDoctorAvailabilityAsync(
        ClaimsPrincipal principal,
        DateOnly? date,
        IAppointmentService service,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        return userId is null
            ? Results.Unauthorized()
            : Results.Ok(await service.GetDoctorAvailabilityAsync(userId, date, cancellationToken));
    }

    private static async Task<IResult> CreateAvailabilityAsync(
        ClaimsPrincipal principal,
        CreateAvailabilityRequest request,
        IAppointmentService service,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var result = await service.CreateAvailabilityAsync(userId, request, cancellationToken);
        return result.Succeeded
            ? Results.Created($"/api/doctor/availability/{result.Value!.Id}", result.Value)
            : AvailabilityProblem(result.ErrorCode!);
    }

    private static async Task<IResult> GetReceptionAppointmentsAsync(
        DateOnly? date,
        string? search,
        TimeProvider timeProvider,
        IAppointmentService service,
        CancellationToken cancellationToken)
    {
        if (search?.Length > 100)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["search"] = ["La búsqueda no puede superar 100 caracteres."]
            });
        }

        var effectiveDate = date ?? DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        return Results.Ok(await service.GetReceptionAppointmentsAsync(
            effectiveDate,
            search,
            cancellationToken));
    }

    private static async Task<IResult> GetAdminAppointmentsAsync(
        DateOnly? date,
        string? search,
        IAppointmentService service,
        CancellationToken cancellationToken)
    {
        if (search?.Length > 100)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["search"] = ["La búsqueda no puede superar 100 caracteres."]
            });
        }

        return Results.Ok(await service.GetAdminAppointmentsAsync(date, search, cancellationToken));
    }

    private static async Task<IResult> ReceptionCheckInAsync(
        Guid appointmentId,
        IAppointmentService service,
        CancellationToken cancellationToken) =>
        ReceptionResult(await service.ReceptionCheckInAsync(appointmentId, cancellationToken));

    private static async Task<IResult> ReceptionMarkNoShowAsync(
        Guid appointmentId,
        IAppointmentService service,
        CancellationToken cancellationToken) =>
        ReceptionResult(await service.ReceptionMarkNoShowAsync(appointmentId, cancellationToken));

    private static async Task<IResult> ReceptionCancelAsync(
        Guid appointmentId,
        IAppointmentService service,
        CancellationToken cancellationToken) =>
        ReceptionResult(await service.ReceptionCancelAsync(appointmentId, cancellationToken));

    private static async Task<IResult> ReceptionRescheduleAsync(
        Guid appointmentId,
        RescheduleAppointmentRequest request,
        IAppointmentService service,
        CancellationToken cancellationToken)
    {
        var errors = ValidateReschedule(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        return ReceptionResult(await service.ReceptionRescheduleAsync(
            appointmentId,
            request,
            cancellationToken));
    }

    private static IResult ReceptionResult(AppointmentResult<ReceptionAppointmentSummary> result) =>
        result.Succeeded
            ? Results.Ok(result.Value)
            : result.ErrorCode switch
            {
                "not_found" or "slot_not_found" or "invalid_specialty" => Results.NotFound(),
                "past_slot" => Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["availabilityId"] = ["El nuevo horario debe estar en el futuro."]
                }),
                "invalid_status" or "not_today" => Results.Problem(
                    title: "La acción no está permitida para el estado o la fecha de la cita.",
                    statusCode: StatusCodes.Status409Conflict),
                "slot_occupied" => Results.Problem(
                    title: "El horario seleccionado ya está ocupado.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
            };

    private static Dictionary<string, string[]> Validate(CreateAppointmentRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.DoctorId == Guid.Empty)
        {
            errors["doctorId"] = ["Selecciona un médico."];
        }
        if (request.SpecialtyId == Guid.Empty)
        {
            errors["specialtyId"] = ["Selecciona una especialidad."];
        }
        if (request.AvailabilityId == Guid.Empty)
        {
            errors["availabilityId"] = ["Selecciona un horario disponible."];
        }
        return errors;
    }

    private static Dictionary<string, string[]> ValidateReschedule(RescheduleAppointmentRequest request) =>
        Validate(new CreateAppointmentRequest
        {
            DoctorId = request.DoctorId,
            SpecialtyId = request.SpecialtyId,
            AvailabilityId = request.AvailabilityId
        });

    private static IResult BookingProblem(string errorCode) => errorCode switch
    {
        "past_slot" => Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["availabilityId"] = ["No se puede reservar una fecha u hora pasada."]
        }),
        "slot_not_found" or "invalid_specialty" => Results.Problem(
            title: "El horario seleccionado ya no está disponible.",
            statusCode: StatusCodes.Status404NotFound),
        "slot_occupied" => Results.Problem(
            title: "El horario acaba de ser reservado.",
            detail: "Selecciona otro horario disponible.",
            statusCode: StatusCodes.Status409Conflict),
        _ => Results.Problem(
            title: "No fue posible reservar la cita.",
            statusCode: StatusCodes.Status500InternalServerError)
    };

    private static IResult AvailabilityProblem(string errorCode) => errorCode switch
    {
        "past_slot" => Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["startsAt"] = ["La disponibilidad debe comenzar en el futuro."]
        }),
        "invalid_range" => Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["endsAt"] = ["La hora de fin debe ser posterior a la hora de inicio."]
        }),
        "overlapping_slot" => Results.Problem(
            title: "La disponibilidad se cruza con otro horario.",
            statusCode: StatusCodes.Status409Conflict),
        "doctor_not_found" => Results.NotFound(),
        _ => Results.Problem(
            title: "No fue posible publicar el horario.",
            statusCode: StatusCodes.Status500InternalServerError)
    };

    private static string? GetUserId(ClaimsPrincipal principal) =>
        principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
}
