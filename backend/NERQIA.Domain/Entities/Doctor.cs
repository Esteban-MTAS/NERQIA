namespace NERQIA.Domain.Entities;

public sealed class Doctor
{
    public Guid Id { get; set; }

    public required string UserId { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<DoctorSpecialty> DoctorSpecialties { get; set; } = [];
}
