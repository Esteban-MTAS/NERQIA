namespace NERQIA.Domain.Entities;

public sealed class Specialty
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    public required string NormalizedName { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<DoctorSpecialty> DoctorSpecialties { get; set; } = [];

    public ICollection<Appointment> Appointments { get; set; } = [];
}
