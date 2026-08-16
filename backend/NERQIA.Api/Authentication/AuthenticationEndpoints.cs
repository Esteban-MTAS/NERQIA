using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using NERQIA.Application.Authentication;
using NERQIA.Application.Validation;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Api.Authentication;

public static class AuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapAuthenticationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var authentication = endpoints.MapGroup("/api/auth")
            .WithTags("Authentication");

        authentication.MapPost("/register", RegisterPatientAsync)
            .RequireRateLimiting("authentication")
            .Produces(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        authentication.MapPost("/login", LoginAsync)
            .RequireRateLimiting("authentication")
            .Produces<AuthenticatedUser>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        authentication.MapGet("/me", GetCurrentUserAsync)
            .RequireAuthorization()
            .Produces<AuthenticatedUser>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        authentication.MapPost("/logout", LogoutAsync)
            .RequireAuthorization()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        endpoints.MapGet("/api/access/paciente", () =>
                Results.Ok(new RoleAccessResponse(
                    SystemRoles.Paciente,
                    "Tu acceso de paciente está activo.")))
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Paciente))
            .WithTags("Role access");

        endpoints.MapGet("/api/access/medico", () =>
                Results.Ok(new RoleAccessResponse(
                    SystemRoles.Medico,
                    "Tu acceso médico está activo.")))
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Medico))
            .WithTags("Role access");

        endpoints.MapGet("/api/access/recepcionista", () =>
                Results.Ok(new RoleAccessResponse(
                    SystemRoles.Recepcionista,
                    "Tu acceso de recepción está activo.")))
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Recepcionista))
            .WithTags("Role access");

        endpoints.MapGet("/api/access/administrador", () =>
                Results.Ok(new RoleAccessResponse(
                    SystemRoles.Administrador,
                    "Tu acceso administrativo está activo.")))
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Administrador))
            .WithTags("Role access");

        return endpoints;
    }

    private static async Task<IResult> RegisterPatientAsync(
        RegisterRequest request,
        IAuthenticationService authenticationService,
        CancellationToken cancellationToken)
    {
        var validationErrors = RequestValidation.Validate(request);
        if (validationErrors.Count > 0)
        {
            return Results.ValidationProblem(validationErrors);
        }

        var result = await authenticationService.RegisterPatientAsync(request, cancellationToken);

        return result.ErrorCode switch
        {
            null => Results.Created("/api/auth/login", new
            {
                message = "Cuenta creada correctamente.",
                loginUrl = "/login"
            }),
            "duplicate_email" => Results.Problem(
                title: "No fue posible crear la cuenta.",
                detail: "El correo ya está registrado.",
                statusCode: StatusCodes.Status409Conflict),
            "invalid_password" => Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["password"] =
                [
                    "La contraseña debe tener al menos 10 caracteres, mayúscula, minúscula, número y símbolo."
                ]
            }),
            _ => Results.Problem(
                title: "No fue posible crear la cuenta.",
                statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        IAuthenticationService authenticationService,
        HttpContext httpContext,
        IWebHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        var validationErrors = RequestValidation.Validate(request);
        if (validationErrors.Count > 0)
        {
            return Results.ValidationProblem(validationErrors);
        }

        var result = await authenticationService.LoginAsync(request, cancellationToken);

        if (!result.Succeeded || result.Ticket is null)
        {
            return Results.Problem(
                title: "No fue posible iniciar sesión.",
                detail: "Correo o contraseña incorrectos.",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        httpContext.Response.Cookies.Append(
            AuthenticationCookie.Name,
            result.Ticket.AccessToken,
            CreateCookieOptions(result.Ticket.ExpiresAt, environment));

        return Results.Ok(result.Ticket.User);
    }

    private static async Task<IResult> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        IAuthenticationService authenticationService,
        CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Results.Unauthorized();
        }

        var user = await authenticationService.GetUserAsync(userId, cancellationToken);

        return user is null
            ? Results.Unauthorized()
            : Results.Ok(user);
    }

    private static async Task<IResult> LogoutAsync(
        ClaimsPrincipal principal,
        IAuthenticationService authenticationService,
        HttpContext httpContext,
        IWebHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        var userId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var sessionId = principal.FindFirstValue(JwtRegisteredClaimNames.Jti);

        if (!string.IsNullOrWhiteSpace(userId)
            && !string.IsNullOrWhiteSpace(sessionId))
        {
            await authenticationService.LogoutAsync(
                userId,
                sessionId,
                cancellationToken);
        }

        httpContext.Response.Cookies.Delete(
            AuthenticationCookie.Name,
            CreateCookieOptions(DateTimeOffset.UnixEpoch, environment));

        return Results.NoContent();
    }

    private static CookieOptions CreateCookieOptions(
        DateTimeOffset expiresAt,
        IWebHostEnvironment environment) => new()
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = expiresAt,
            IsEssential = true
        };

    private sealed record RoleAccessResponse(string Role, string Message);
}