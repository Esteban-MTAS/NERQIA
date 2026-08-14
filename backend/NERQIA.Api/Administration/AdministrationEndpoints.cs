using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using NERQIA.Application.Administration;
using NERQIA.Application.Authentication;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Api.Administration;

public static class AdministrationEndpoints
{
    public static IEndpointRouteBuilder MapAdministrationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/admin")
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Administrador))
            .WithTags("Administration");

        admin.MapGet("/dashboard", async (
                IAdministrationService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetDashboardAsync(cancellationToken)))
            .Produces<AdminDashboardSummary>();
        admin.MapGet("/users", async (
                string? role,
                string? search,
                IAdministrationService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.GetUsersAsync(role, search, cancellationToken)))
            .Produces<IReadOnlyCollection<AdminUserSummary>>();
        admin.MapPost("/users", CreateStaffUserAsync)
            .Produces<AdminUserSummary>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapPatch("/users/{userId}/active", SetUserActiveAsync)
            .Produces<AdminUserSummary>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }

    private static async Task<IResult> CreateStaffUserAsync(
        CreateStaffUserRequest request,
        IAdministrationService service,
        CancellationToken cancellationToken)
    {
        var errors = Validate(request);
        if (errors.Count > 0) return Results.ValidationProblem(errors);

        var result = await service.CreateStaffUserAsync(request, cancellationToken);
        return result.Succeeded
            ? Results.Created($"/api/admin/users/{result.Value!.Id}", result.Value)
            : result.ErrorCode switch
            {
                "duplicate_email" => Results.Problem(
                    title: "El correo ya está registrado.",
                    statusCode: StatusCodes.Status409Conflict),
                "invalid_role" => Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["role"] = ["Solo se pueden crear usuarios de recepción o administración desde este formulario."]
                }),
                "invalid_password" => Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["password"] = ["La contraseña debe tener al menos 10 caracteres, mayúscula, minúscula, número y símbolo."]
                }),
                _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
            };
    }

    private static async Task<IResult> SetUserActiveAsync(
        ClaimsPrincipal principal,
        string userId,
        ActiveStateRequest request,
        IAdministrationService service,
        CancellationToken cancellationToken)
    {
        var actorUserId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrWhiteSpace(actorUserId)) return Results.Unauthorized();

        var result = await service.SetUserActiveAsync(
            actorUserId,
            userId,
            request.IsActive,
            cancellationToken);
        return result.Succeeded
            ? Results.Ok(result.Value)
            : result.ErrorCode switch
            {
                "not_found" => Results.NotFound(),
                "self_deactivation" => Results.Problem(
                    title: "No puedes desactivar tu propia cuenta.",
                    statusCode: StatusCodes.Status409Conflict),
                "last_administrator" => Results.Problem(
                    title: "Debe permanecer al menos un administrador activo.",
                    statusCode: StatusCodes.Status409Conflict),
                _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
            };
    }

    private static Dictionary<string, string[]> Validate(CreateStaffUserRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateName(errors, "firstName", request.FirstName, "nombre");
        ValidateName(errors, "lastName", request.LastName, "apellido");
        if (!MailAddress.TryCreate(request.Email?.Trim(), out _))
        {
            errors["email"] = ["Ingresa un correo válido."];
        }
        if (request.Password.Length is < AuthenticationConstants.PasswordMinimumLength or > 128)
        {
            errors["password"] = ["La contraseña debe contener entre 10 y 128 caracteres."];
        }
        if (request.PhoneNumber?.Length > 30)
        {
            errors["phoneNumber"] = ["El teléfono no puede superar 30 caracteres."];
        }
        return errors;
    }

    private static void ValidateName(
        Dictionary<string, string[]> errors,
        string field,
        string value,
        string label)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length is < 2 or > 80)
        {
            errors[field] = [$"El {label} debe contener entre 2 y 80 caracteres."];
        }
    }

    public sealed class ActiveStateRequest
    {
        public bool IsActive { get; init; }
    }
}
