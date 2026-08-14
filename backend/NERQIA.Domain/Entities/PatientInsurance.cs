namespace NERQIA.Domain.Entities;

public sealed class PatientInsurance
{
    public Guid Id { get; set; }

    public required string PatientUserId { get; set; }

    public Guid ArsPlanId { get; set; }

    public ArsPlan ArsPlan { get; set; } = null!;

    public required string AffiliateNumber { get; set; }

    public InsuranceMembershipStatus MembershipStatus { get; set; }

    public InsuranceAuthorizationStatus AuthorizationStatus { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
