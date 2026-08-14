namespace NERQIA.Application.Insurance;

public sealed class SaveArsProviderRequest
{
    public string Name { get; init; } = string.Empty;
}

public sealed class SaveArsPlanRequest
{
    public Guid ArsProviderId { get; init; }

    public string Name { get; init; } = string.Empty;

    public decimal CoveragePercentage { get; init; }

    public decimal Copay { get; init; }

    public bool RequiresAuthorization { get; init; }
}

public sealed class SavePatientInsuranceRequest
{
    public Guid ArsPlanId { get; init; }

    public string AffiliateNumber { get; init; } = string.Empty;

    public string MembershipStatus { get; init; } = string.Empty;

    public string AuthorizationStatus { get; init; } = string.Empty;
}

public sealed record ArsProviderSummary(Guid Id, string Name, bool IsActive, bool IsSimulated);

public sealed record ArsPlanSummary(
    Guid Id,
    Guid ArsProviderId,
    string ArsProviderName,
    string Name,
    decimal CoveragePercentage,
    decimal Copay,
    bool RequiresAuthorization,
    bool IsActive,
    bool IsSimulated);

public sealed record PatientInsuranceSummary(
    Guid Id,
    string PatientUserId,
    string PatientName,
    string ArsName,
    string PlanName,
    string AffiliateNumber,
    string MembershipStatus,
    decimal CoveragePercentage,
    decimal Copay,
    string AuthorizationStatus,
    bool IsSimulated,
    string SimulationNotice);

public sealed record InsuranceResult<T>(T? Value, string? ErrorCode)
{
    public bool Succeeded => ErrorCode is null;

    public static InsuranceResult<T> Success(T value) => new(value, null);

    public static InsuranceResult<T> Failure(string errorCode) => new(default, errorCode);
}
