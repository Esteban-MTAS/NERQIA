using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using NERQIA.Application.Insurance;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Api.Insurance;

public static class InsuranceEndpoints
{
    public static IEndpointRouteBuilder MapInsuranceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin/insurance")
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Administrador))
            .WithTags("ARS administration");

        admin.MapGet("/providers", async (
                bool? includeInactive,
                IInsuranceService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetProvidersAsync(includeInactive ?? true, cancellationToken)))
            .Produces<IReadOnlyCollection<ArsProviderSummary>>();
        admin.MapPost("/providers", CreateProviderAsync)
            .Produces<ArsProviderSummary>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapPut("/providers/{providerId:guid}", UpdateProviderAsync)
            .Produces<ArsProviderSummary>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapPatch("/providers/{providerId:guid}/active", SetProviderActiveAsync)
            .Produces<ArsProviderSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin.MapGet("/plans", async (
                bool? includeInactive,
                IInsuranceService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetPlansAsync(includeInactive ?? true, cancellationToken)))
            .Produces<IReadOnlyCollection<ArsPlanSummary>>();
        admin.MapPost("/plans", CreatePlanAsync)
            .Produces<ArsPlanSummary>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapPut("/plans/{planId:guid}", UpdatePlanAsync)
            .Produces<ArsPlanSummary>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapPatch("/plans/{planId:guid}/active", SetPlanActiveAsync)
            .Produces<ArsPlanSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        admin.MapGet("/patients/{patientUserId}", async (
                string patientUserId,
                IInsuranceService service,
                CancellationToken cancellationToken) =>
                await service.GetPatientInsuranceAsync(patientUserId, cancellationToken) is { } insurance
                    ? Results.Ok(insurance)
                    : Results.NotFound())
            .Produces<PatientInsuranceSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPut("/patients/{patientUserId}", SavePatientInsuranceAsync)
            .Produces<PatientInsuranceSummary>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var reception = endpoints.MapGroup("/api/reception/insurance")
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Recepcionista))
            .WithTags("Reception insurance");

        reception.MapGet("/providers", async (
                IInsuranceService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetProvidersAsync(false, cancellationToken)))
            .Produces<IReadOnlyCollection<ArsProviderSummary>>();

        reception.MapGet("/plans", async (
                Guid? providerId,
                IInsuranceService service,
                CancellationToken cancellationToken) =>
            {
                var plans = await service.GetPlansAsync(false, cancellationToken);
                return Results.Ok(providerId is null
                    ? plans
                    : plans.Where(plan => plan.ArsProviderId == providerId.Value));
            })
            .Produces<IReadOnlyCollection<ArsPlanSummary>>();

        reception.MapGet("/patients/{patientUserId}", async (
                string patientUserId,
                IInsuranceService service,
                CancellationToken cancellationToken) =>
                await service.GetPatientInsuranceAsync(patientUserId, cancellationToken) is { } insurance
                    ? Results.Ok(insurance)
                    : Results.NoContent())
            .Produces<PatientInsuranceSummary>()
            .Produces(StatusCodes.Status204NoContent);

        reception.MapPut("/patients/{patientUserId}", SavePatientInsuranceAsync)
            .Produces<PatientInsuranceSummary>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        endpoints.MapGet("/api/patient/insurance", GetOwnInsuranceAsync)
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Paciente))
            .WithTags("Patient ARS")
            .Produces<PatientInsuranceSummary>()
            .Produces(StatusCodes.Status204NoContent);

        return endpoints;
    }

    private static async Task<IResult> CreateProviderAsync(
        SaveArsProviderRequest request,
        IInsuranceService service,
        CancellationToken cancellationToken)
    {
        var errors = ValidateProvider(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        var result = await service.CreateProviderAsync(request, cancellationToken);
        return InsuranceProblem(result, value =>
            Results.Created($"/api/admin/insurance/providers/{value.Id}", value));
    }

    private static async Task<IResult> UpdateProviderAsync(
        Guid providerId,
        SaveArsProviderRequest request,
        IInsuranceService service,
        CancellationToken cancellationToken)
    {
        var errors = ValidateProvider(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        return InsuranceProblem(
            await service.UpdateProviderAsync(providerId, request, cancellationToken),
            value => Results.Ok(value));
    }

    private static async Task<IResult> SetProviderActiveAsync(
        Guid providerId,
        ActiveStateRequest request,
        IInsuranceService service,
        CancellationToken cancellationToken) =>
        InsuranceProblem(
            await service.SetProviderActiveAsync(providerId, request.IsActive, cancellationToken),
            value => Results.Ok(value));

    private static async Task<IResult> CreatePlanAsync(
        SaveArsPlanRequest request,
        IInsuranceService service,
        CancellationToken cancellationToken)
    {
        var errors = ValidatePlan(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        var result = await service.CreatePlanAsync(request, cancellationToken);
        return InsuranceProblem(result, value =>
            Results.Created($"/api/admin/insurance/plans/{value.Id}", value));
    }

    private static async Task<IResult> UpdatePlanAsync(
        Guid planId,
        SaveArsPlanRequest request,
        IInsuranceService service,
        CancellationToken cancellationToken)
    {
        var errors = ValidatePlan(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        return InsuranceProblem(
            await service.UpdatePlanAsync(planId, request, cancellationToken),
            value => Results.Ok(value));
    }

    private static async Task<IResult> SetPlanActiveAsync(
        Guid planId,
        ActiveStateRequest request,
        IInsuranceService service,
        CancellationToken cancellationToken) =>
        InsuranceProblem(
            await service.SetPlanActiveAsync(planId, request.IsActive, cancellationToken),
            value => Results.Ok(value));

    private static async Task<IResult> SavePatientInsuranceAsync(
        string patientUserId,
        SavePatientInsuranceRequest request,
        IInsuranceService service,
        CancellationToken cancellationToken)
    {
        var errors = ValidatePatientInsurance(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);
        return InsuranceProblem(
            await service.SavePatientInsuranceAsync(patientUserId, request, cancellationToken),
            value => Results.Ok(value));
    }

    private static async Task<IResult> GetOwnInsuranceAsync(
        ClaimsPrincipal principal,
        IInsuranceService service,
        CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrWhiteSpace(userId)) return Results.Unauthorized();
        var insurance = await service.GetPatientInsuranceAsync(userId, cancellationToken);
        return insurance is null ? Results.NoContent() : Results.Ok(insurance);
    }

    private static IResult InsuranceProblem<T>(
        InsuranceResult<T> result,
        Func<T, IResult> success) => result.Succeeded
        ? success(result.Value!)
        : result.ErrorCode switch
        {
            "not_found" or "provider_not_found" or "plan_not_found" or "patient_not_found" => Results.NotFound(),
            "duplicate" or "duplicate_affiliate" => Results.Problem(
                title: "Ya existe un registro con esos datos.",
                statusCode: StatusCodes.Status409Conflict),
            "provider_inactive" => Results.Problem(
                title: "Activa primero la ARS asociada.",
                statusCode: StatusCodes.Status409Conflict),
            "invalid_status" => Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["status"] = ["El estado indicado no es válido."]
            }),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
        };

    private static Dictionary<string, string[]> ValidateProvider(SaveArsProviderRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length is < 2 or > 120)
        {
            errors["name"] = ["El nombre debe contener entre 2 y 120 caracteres."];
        }
        return errors;
    }

    private static Dictionary<string, string[]> ValidatePlan(SaveArsPlanRequest request)
    {
        var errors = ValidateProvider(new SaveArsProviderRequest { Name = request.Name });
        if (errors.Remove("name", out var nameErrors)) errors["name"] = nameErrors;
        if (request.ArsProviderId == Guid.Empty) errors["arsProviderId"] = ["Selecciona una ARS."];
        if (request.CoveragePercentage is < 0 or > 100) errors["coveragePercentage"] = ["La cobertura debe estar entre 0 y 100."];
        if (request.Copay < 0) errors["copay"] = ["El copago no puede ser negativo."];
        return errors;
    }

    private static Dictionary<string, string[]> ValidatePatientInsurance(SavePatientInsuranceRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request.ArsPlanId == Guid.Empty) errors["arsPlanId"] = ["Selecciona un plan."];
        if (string.IsNullOrWhiteSpace(request.AffiliateNumber)
            || request.AffiliateNumber.Trim().Length is < 2 or > 80)
        {
            errors["affiliateNumber"] = ["El número de afiliado debe contener entre 2 y 80 caracteres."];
        }
        return errors;
    }

    public sealed class ActiveStateRequest
    {
        public bool IsActive { get; init; }
    }
}
