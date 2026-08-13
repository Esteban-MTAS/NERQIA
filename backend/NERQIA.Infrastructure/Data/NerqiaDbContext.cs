using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NERQIA.Domain.Entities;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Infrastructure.Data;

public sealed class NerqiaDbContext(
    DbContextOptions<NerqiaDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole, string>(options)
{
    public DbSet<Doctor> Doctors => Set<Doctor>();

    public DbSet<Specialty> Specialties => Set<Specialty>();

    public DbSet<DoctorSpecialty> DoctorSpecialties => Set<DoctorSpecialty>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FirstName)
                .HasMaxLength(80)
                .IsRequired();
            entity.Property(user => user.LastName)
                .HasMaxLength(80)
                .IsRequired();
        });

        builder.Entity<Doctor>(entity =>
        {
            entity.ToTable("Doctors");
            entity.HasKey(doctor => doctor.Id);
            entity.Property(doctor => doctor.UserId)
                .HasMaxLength(450)
                .IsRequired();
            entity.HasIndex(doctor => doctor.UserId).IsUnique();
            entity.HasOne<ApplicationUser>()
                .WithOne()
                .HasForeignKey<Doctor>(doctor => doctor.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Specialty>(entity =>
        {
            entity.ToTable("Specialties");
            entity.HasKey(specialty => specialty.Id);
            entity.Property(specialty => specialty.Name)
                .HasMaxLength(100)
                .IsRequired();
            entity.Property(specialty => specialty.NormalizedName)
                .HasMaxLength(100)
                .IsRequired();
            entity.HasIndex(specialty => specialty.NormalizedName).IsUnique();
        });

        builder.Entity<DoctorSpecialty>(entity =>
        {
            entity.ToTable("DoctorSpecialties");
            entity.HasKey(link => new { link.DoctorId, link.SpecialtyId });
            entity.HasOne(link => link.Doctor)
                .WithMany(doctor => doctor.DoctorSpecialties)
                .HasForeignKey(link => link.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(link => link.Specialty)
                .WithMany(specialty => specialty.DoctorSpecialties)
                .HasForeignKey(link => link.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<IdentityRole>().HasData(
            CreateRole("11111111-1111-1111-1111-111111111111", SystemRoles.Paciente),
            CreateRole("22222222-2222-2222-2222-222222222222", SystemRoles.Medico),
            CreateRole("33333333-3333-3333-3333-333333333333", SystemRoles.Administrador));
    }

    private static IdentityRole CreateRole(string id, string name) => new()
    {
        Id = id,
        Name = name,
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = id
    };
}
