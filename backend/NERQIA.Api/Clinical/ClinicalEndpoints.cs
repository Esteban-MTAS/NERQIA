using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using NERQIA.Application.Clinical;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Api.Clinical;

public static class ClinicalEndpoints
{
    public static IEndpointRouteBuilder MapClinicalEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var doctor = endpoints.MapGroup("/api/doctor")
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Medico))
            .WithTags("Clinical care");
        doctor.MapPatch("/appointments/{appointmentId:guid}/start-consultation", StartAsync)
            .Produces<ClinicalAppointmentState>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        doctor.MapPost("/appointments/{appointmentId:guid}/consultation", CompleteAsync)
            .Produces<ClinicalHistoryItem>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        doctor.MapGet("/patients/{patientUserId}/history", GetDoctorPatientHistoryAsync)
            .Produces<IReadOnlyCollection<ClinicalHistoryItem>>()
            .ProducesProblem(StatusCodes.Status403Forbidden);

        endpoints.MapGet("/api/patient/history", GetPatientHistoryAsync)
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Paciente))
            .WithTags("Patient history")
            .Produces<IReadOnlyCollection<ClinicalHistoryItem>>();

        return endpoints;
    }

    private static async Task<IResult> StartAsync(
        ClaimsPrincipal principal,
        Guid appointmentId,
        IClinicalService service,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var result = await service.StartConsultationAsync(userId, appointmentId, cancellationToken);
        return ClinicalProblem(result, value => Results.Ok(value));
    }

    private static async Task<IResult> CompleteAsync(
        ClaimsPrincipal principal,
        Guid appointmentId,
        CompleteConsultationRequest request,
        IClinicalService service,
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

        var result = await service.CompleteConsultationAsync(
            userId,
            appointmentId,
            request,
            cancellationToken);
        return ClinicalProblem(
            result,
            value => Results.Created($"/api/patient/history#{value.ConsultationId}", value));
    }

    private static async Task<IResult> GetPatientHistoryAsync(
        ClaimsPrincipal principal,
        IClinicalService service,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        return userId is null
            ? Results.Unauthorized()
            : Results.Ok(await service.GetPatientHistoryAsync(userId, cancellationToken));
    }

    private static async Task<IResult> GetDoctorPatientHistoryAsync(
        ClaimsPrincipal principal,
        string patientUserId,
        IClinicalService service,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId(principal);
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var result = await service.GetDoctorPatientHistoryAsync(
            userId,
            patientUserId,
            cancellationToken);
        return result.Succeeded
            ? Results.Ok(result.Value)
            : Results.Problem(
                title: "No existe una relación asistencial que autorice esta consulta.",
                statusCode: StatusCodes.Status403Forbidden);
    }

    private static IResult ClinicalProblem<T>(
        ClinicalResult<T> result,
        Func<T, IResult> success) => result.Succeeded
        ? success(result.Value!)
        : result.ErrorCode switch
        {
            "not_found" => Results.NotFound(),
            "invalid_status" => Results.Problem(
                title: "La transición clínica no está permitida para el estado actual.",
                statusCode: StatusCodes.Status409Conflict),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };

    private static Dictionary<string, string[]> Validate(CompleteConsultationRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateText(errors, "diagnosis", request.Diagnosis, 2000, "Registra el diagnóstico.");
        ValidateText(errors, "observations", request.Observations, 4000, "Registra las observaciones.");
        ValidateText(errors, "instructions", request.Instructions, 4000, "Registra las indicaciones.");
        return errors;
    }

    private static void ValidateText(
        Dictionary<string, string[]> errors,
        string field,
        string value,
        int maximumLength,
        string requiredMessage)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[field] = [requiredMessage];
        }
        else if (value.Trim().Length > maximumLength)
        {
            errors[field] = [$"El campo no puede superar {maximumLength} caracteres."];
        }
    }

    private static string? GetUserId(ClaimsPrincipal principal) =>
        principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
}
