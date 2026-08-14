namespace NERQIA.Domain.Entities;

public sealed class ArsProvider
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public required string NormalizedName { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsSimulated { get; set; } = true;

    public ICollection<ArsPlan> Plans { get; set; } = [];
}
