using NERQIA.Application.MedicalCatalog;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Api.MedicalCatalog;

public static class MedicalCatalogEndpoints
{
    public static IEndpointRouteBuilder MapMedicalCatalogEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin")
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Administrador));

        var doctors = admin.MapGroup("/doctors").WithTags("Doctors");
        doctors.MapGet("/", GetDoctorsAsync)
            .Produces<IReadOnlyCollection<DoctorSummary>>();
        doctors.MapGet("/{id:guid}", GetDoctorAsync)
            .Produces<DoctorSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        doctors.MapPost("/", CreateDoctorAsync)
            .Produces<DoctorSummary>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        doctors.MapPut("/{id:guid}", UpdateDoctorAsync)
            .Produces<DoctorSummary>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        doctors.MapPatch("/{id:guid}/status", ChangeDoctorStatusAsync)
            .Produces<DoctorSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        var specialties = admin.MapGroup("/specialties").WithTags("Specialties");
        specialties.MapGet("/", GetSpecialtiesAsync)
            .Produces<IReadOnlyCollection<SpecialtySummary>>();
        specialties.MapGet("/{id:guid}", GetSpecialtyAsync)
            .Produces<SpecialtySummary>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        specialties.MapPost("/", CreateSpecialtyAsync)
            .Produces<SpecialtySummary>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        specialties.MapPut("/{id:guid}", UpdateSpecialtyAsync)
            .Produces<SpecialtySummary>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        specialties.MapPatch("/{id:guid}/status", ChangeSpecialtyStatusAsync)
            .Produces<SpecialtySummary>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<IResult> GetDoctorsAsync(
        string? search,
        IMedicalCatalogService service,
        CancellationToken cancellationToken) =>
        Results.Ok(await service.GetDoctorsAsync(search, cancellationToken));

    private static async Task<IResult> GetDoctorAsync(
        Guid id,
        IMedicalCatalogService service,
        CancellationToken cancellationToken)
    {
        var doctor = await service.GetDoctorAsync(id, cancellationToken);
        return doctor is null ? Results.NotFound() : Results.Ok(doctor);
    }

    private static async Task<IResult> CreateDoctorAsync(
        CreateDoctorRequest request,
        IMedicalCatalogService service,
        CancellationToken cancellationToken)
    {
        var errors = MedicalCatalogValidation.Validate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var result = await service.CreateDoctorAsync(request, cancellationToken);
        return result.Succeeded
            ? Results.Created($"/api/admin/doctors/{result.Value!.Id}", result.Value)
            : ToDoctorProblem(result.ErrorCode!);
    }

    private static async Task<IResult> UpdateDoctorAsync(
        Guid id,
        UpdateDoctorRequest request,
        IMedicalCatalogService service,
        CancellationToken cancellationToken)
    {
        var errors = MedicalCatalogValidation.Validate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var result = await service.UpdateDoctorAsync(id, request, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : ToDoctorProblem(result.ErrorCode!);
    }

    private static async Task<IResult> ChangeDoctorStatusAsync(
        Guid id,
        ChangeActiveStatusRequest request,
        IMedicalCatalogService service,
        CancellationToken cancellationToken)
    {
        var result = await service.ChangeDoctorStatusAsync(id, request.IsActive, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : ToDoctorProblem(result.ErrorCode!);
    }

    private static async Task<IResult> GetSpecialtiesAsync(
        string? search,
        IMedicalCatalogService service,
        CancellationToken cancellationToken) =>
        Results.Ok(await service.GetSpecialtiesAsync(search, cancellationToken));

    private static async Task<IResult> GetSpecialtyAsync(
        Guid id,
        IMedicalCatalogService service,
        CancellationToken cancellationToken)
    {
        var specialty = await service.GetSpecialtyAsync(id, cancellationToken);
        return specialty is null ? Results.NotFound() : Results.Ok(specialty);
    }

    private static async Task<IResult> CreateSpecialtyAsync(
        CreateSpecialtyRequest request,
        IMedicalCatalogService service,
        CancellationToken cancellationToken)
    {
        var errors = MedicalCatalogValidation.Validate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var result = await service.CreateSpecialtyAsync(request, cancellationToken);
        return result.Succeeded
            ? Results.Created($"/api/admin/specialties/{result.Value!.Id}", result.Value)
            : ToSpecialtyProblem(result.ErrorCode!);
    }

    private static async Task<IResult> UpdateSpecialtyAsync(
        Guid id,
        UpdateSpecialtyRequest request,
        IMedicalCatalogService service,
        CancellationToken cancellationToken)
    {
        var errors = MedicalCatalogValidation.Validate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var result = await service.UpdateSpecialtyAsync(id, request, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : ToSpecialtyProblem(result.ErrorCode!);
    }

    private static async Task<IResult> ChangeSpecialtyStatusAsync(
        Guid id,
        ChangeActiveStatusRequest request,
        IMedicalCatalogService service,
        CancellationToken cancellationToken)
    {
        var result = await service.ChangeSpecialtyStatusAsync(id, request.IsActive, cancellationToken);
        return result.Succeeded ? Results.Ok(result.Value) : ToSpecialtyProblem(result.ErrorCode!);
    }

    private static IResult ToDoctorProblem(string errorCode) => errorCode switch
    {
        "not_found" => Results.Problem(
            title: "Médico no encontrado.",
            statusCode: StatusCodes.Status404NotFound),
        "duplicate_email" => Results.Problem(
            title: "No fue posible guardar el médico.",
            detail: "El correo ya está registrado.",
            statusCode: StatusCodes.Status409Conflict),
        "inactive_or_unknown_specialty" => Results.ValidationProblem(
            new Dictionary<string, string[]>
            {
                ["specialtyIds"] = ["Solo se pueden realizar nuevas asignaciones con especialidades activas."]
            }),
        "invalid_password" => Results.ValidationProblem(
            new Dictionary<string, string[]>
            {
                ["password"] = ["La contraseña no cumple la política de seguridad."]
            }),
        _ => Results.Problem(
            title: "No fue posible guardar el médico.",
            statusCode: StatusCodes.Status500InternalServerError)
    };

    private static IResult ToSpecialtyProblem(string errorCode) => errorCode switch
    {
        "not_found" => Results.Problem(
            title: "Especialidad no encontrada.",
            statusCode: StatusCodes.Status404NotFound),
        "duplicate_specialty" => Results.Problem(
            title: "No fue posible guardar la especialidad.",
            detail: "Ya existe una especialidad con ese nombre.",
            statusCode: StatusCodes.Status409Conflict),
        _ => Results.Problem(
            title: "No fue posible guardar la especialidad.",
            statusCode: StatusCodes.Status500InternalServerError)
    };
}
