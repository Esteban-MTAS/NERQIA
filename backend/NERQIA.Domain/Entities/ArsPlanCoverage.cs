namespace NERQIA.Domain.Entities;

public sealed class ArsPlanCoverage
{
    public Guid Id { get; set; }

    public Guid ArsPlanId { get; set; }

    public ArsPlan ArsPlan { get; set; } = null!;

    public required string Category { get; set; }

    public required string ServiceName { get; set; }

    public required string CoverageText { get; set; }

    public decimal? CoveragePercentage { get; set; }

    public decimal? LimitAmount { get; set; }

    public string? LimitUnit { get; set; }

    public bool? RequiresAuthorization { get; set; }

    public required string SourceUrl { get; set; }

    public DateOnly VerifiedAt { get; set; }

    public required string SourceTag { get; set; }
}