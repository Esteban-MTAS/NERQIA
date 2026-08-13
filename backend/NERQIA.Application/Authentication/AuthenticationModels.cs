namespace NERQIA.Application.Authentication;

public sealed record AuthenticatedUser(
    string Id,
    string FirstName,
    string LastName,
    string Email,
    string Role);

public sealed record AuthenticationTicket(
    AuthenticatedUser User,
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string SessionId);

public sealed record AuthenticationResult(
    bool Succeeded,
    string? ErrorCode = null,
    AuthenticationTicket? Ticket = null)
{
    public static AuthenticationResult Success(AuthenticationTicket ticket) =>
        new(true, Ticket: ticket);

    public static AuthenticationResult Failure(string errorCode) =>
        new(false, errorCode);
}

public sealed record RegistrationResult(bool Succeeded, string? ErrorCode = null)
{
    public static RegistrationResult Success() => new(true);

    public static RegistrationResult Failure(string errorCode) => new(false, errorCode);
}
