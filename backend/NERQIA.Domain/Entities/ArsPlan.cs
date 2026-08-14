namespace NERQIA.Domain.Entities;

public sealed class ArsPlan
{
    public Guid Id { get; set; }

    public Guid ArsProviderId { get; set; }

    public ArsProvider ArsProvider { get; set; } = null!;

    public required string Name { get; set; }

    public required string NormalizedName { get; set; }

    public decimal CoveragePercentage { get; set; }

    public decimal Copay { get; set; }

    public bool RequiresAuthorization { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<PatientInsurance> PatientInsurances { get; set; } = [];
}
