namespace NERQIA.Application.Administration;

public sealed record AdminDashboardSummary(
    int ActivePatients,
    int ActiveDoctors,
    int ActiveSpecialties,
    int TodayAppointments,
    int ActiveUsers,
    int ActiveArsPlans);

public sealed record AdminUserSummary(
    string Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string Role,
    bool IsActive);

public sealed class CreateStaffUserRequest
{
    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string? PhoneNumber { get; init; }

    public string Password { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;
}

public sealed class UpdateAdminUserRequest
{
    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string? PhoneNumber { get; init; }

    public string Role { get; init; } = string.Empty;
}

public sealed record AdministrationResult<T>(T? Value, string? ErrorCode)
{
    public bool Succeeded => ErrorCode is null;

    public static AdministrationResult<T> Success(T value) => new(value, null);

    public static AdministrationResult<T> Failure(string errorCode) => new(default, errorCode);
}
