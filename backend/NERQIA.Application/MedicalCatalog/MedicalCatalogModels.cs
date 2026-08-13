namespace NERQIA.Application.MedicalCatalog;

public sealed record SpecialtySummary(
    Guid Id,
    string Name,
    bool IsActive,
    int DoctorCount);

public sealed record DoctorSpecialtySummary(
    Guid Id,
    string Name,
    bool IsActive);

public sealed record DoctorSummary(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    bool IsActive,
    IReadOnlyCollection<DoctorSpecialtySummary> Specialties);

public sealed class CreateDoctorRequest
{
    public required string FirstName { get; init; }

    public required string LastName { get; init; }

    public required string Email { get; init; }

    public required string PhoneNumber { get; init; }

    public required string Password { get; init; }

    public required string ConfirmPassword { get; init; }

    public IReadOnlyCollection<Guid> SpecialtyIds { get; init; } = [];
}

public sealed class UpdateDoctorRequest
{
    public required string FirstName { get; init; }

    public required string LastName { get; init; }

    public required string Email { get; init; }

    public required string PhoneNumber { get; init; }

    public IReadOnlyCollection<Guid> SpecialtyIds { get; init; } = [];
}

public sealed class CreateSpecialtyRequest
{
    public required string Name { get; init; }
}

public sealed class UpdateSpecialtyRequest
{
    public required string Name { get; init; }
}

public sealed class ChangeActiveStatusRequest
{
    public bool IsActive { get; init; }
}

public sealed record MedicalCatalogResult<T>(T? Value, string? ErrorCode)
{
    public bool Succeeded => ErrorCode is null;

    public static MedicalCatalogResult<T> Success(T value) => new(value, null);

    public static MedicalCatalogResult<T> Failure(string errorCode) => new(default, errorCode);
}
