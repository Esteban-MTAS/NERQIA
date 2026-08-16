using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NERQIA.Application.Authentication;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Infrastructure.Authentication;

public sealed class IdentityAuthenticationService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    JwtTokenFactory tokenFactory,
    NerqiaDbContext dbContext) : IAuthenticationService
{
    private const string SessionLoginProvider = "NERQIA";
    private const string SessionTokenPrefix = "session:";

    public async Task<RegistrationResult> RegisterPatientAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = request.Email.Trim();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            return RegistrationResult.Failure("duplicate_email");
        }

        var user = new ApplicationUser
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            UserName = email,
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber)
                ? null
                : request.PhoneNumber.Trim()
        };

        var creation = await userManager.CreateAsync(user, request.Password);
        if (!creation.Succeeded)
        {
            return RegistrationResult.Failure(MapCreationError(creation.Errors));
        }

        var roleAssignment = await userManager.AddToRoleAsync(user, SystemRoles.Paciente);
        if (roleAssignment.Succeeded)
        {
            return RegistrationResult.Success();
        }

        await userManager.DeleteAsync(user);
        return RegistrationResult.Failure("registration_failed");
    }

    public async Task<AuthenticationResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return AuthenticationResult.Failure("invalid_credentials");
        }

        if (!await CanAuthenticateAsync(user, cancellationToken))
        {
            return AuthenticationResult.Failure("invalid_credentials");
        }

        var passwordResult = await signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (!passwordResult.Succeeded)
        {
            return AuthenticationResult.Failure("invalid_credentials");
        }

        var authenticatedUser = await CreateAuthenticatedUserAsync(user);
        if (authenticatedUser is null)
        {
            return AuthenticationResult.Failure("invalid_credentials");
        }

        var ticket = tokenFactory.Create(authenticatedUser);
        var sessionResult = await userManager.SetAuthenticationTokenAsync(
            user,
            SessionLoginProvider,
            SessionTokenPrefix + ticket.SessionId,
            ticket.SessionId);

        return sessionResult.Succeeded
            ? AuthenticationResult.Success(ticket)
            : AuthenticationResult.Failure("login_failed");
    }

    public async Task<AuthenticatedUser?> GetUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId);
        return user is null ? null : await CreateAuthenticatedUserAsync(user);
    }

    public async Task<bool> IsSessionActiveAsync(
        string userId,
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return false;
        }

        if (!await CanAuthenticateAsync(user, cancellationToken))
        {
            return false;
        }

        var storedSessionId = await userManager.GetAuthenticationTokenAsync(
            user,
            SessionLoginProvider,
            SessionTokenPrefix + sessionId);

        return string.Equals(storedSessionId, sessionId, StringComparison.Ordinal);
    }

    public async Task<bool> LogoutAsync(
        string userId,
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return false;
        }

        var result = await userManager.RemoveAuthenticationTokenAsync(
            user,
            SessionLoginProvider,
            SessionTokenPrefix + sessionId);

        return result.Succeeded;
    }

    private async Task<AuthenticatedUser?> CreateAuthenticatedUserAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var role = roles.SingleOrDefault(SystemRoles.All.Contains);

        if (role is null || string.IsNullOrWhiteSpace(user.Email))
        {
            return null;
        }

        return new AuthenticatedUser(
            user.Id,
            user.FirstName,
            user.LastName,
            user.Email,
            role);
    }

    private async Task<bool> CanAuthenticateAsync(
        ApplicationUser user,
        CancellationToken cancellationToken)
    {
        if (!user.IsActive)
        {
            return false;
        }

        if (!await userManager.IsInRoleAsync(user, SystemRoles.Medico))
        {
            return true;
        }

        return await dbContext.Doctors.AnyAsync(
            doctor => doctor.UserId == user.Id && doctor.IsActive,
            cancellationToken);
    }

    private static string MapCreationError(IEnumerable<IdentityError> errors)
    {
        var codes = errors.Select(error => error.Code).ToHashSet(StringComparer.Ordinal);

        if (codes.Contains("DuplicateEmail") || codes.Contains("DuplicateUserName"))
        {
            return "duplicate_email";
        }

        return codes.Any(code => code.StartsWith("Password", StringComparison.Ordinal))
            ? "invalid_password"
            : "registration_failed";
    }
}