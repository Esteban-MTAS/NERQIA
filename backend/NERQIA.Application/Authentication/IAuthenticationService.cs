namespace NERQIA.Application.Authentication;

public interface IAuthenticationService
{
    Task<RegistrationResult> RegisterPatientAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthenticationResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default);

    Task<AuthenticatedUser?> GetUserAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<bool> IsSessionActiveAsync(
        string userId,
        string sessionId,
        CancellationToken cancellationToken = default);

    Task<bool> LogoutAsync(
        string userId,
        string sessionId,
        CancellationToken cancellationToken = default);
}
