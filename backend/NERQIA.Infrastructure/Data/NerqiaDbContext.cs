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

    public DbSet<DoctorAvailability> DoctorAvailabilities => Set<DoctorAvailability>();

    public DbSet<Appointment> Appointments => Set<Appointment>();

    public DbSet<Consultation> Consultations => Set<Consultation>();

    public DbSet<ArsProvider> ArsProviders => Set<ArsProvider>();

    public DbSet<ArsPlan> ArsPlans => Set<ArsPlan>();

    public DbSet<ArsPlanCoverage> ArsPlanCoverages => Set<ArsPlanCoverage>();

    public DbSet<PatientInsurance> PatientInsurances => Set<PatientInsurance>();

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
            entity.Property(user => user.IsActive)
                .HasDefaultValue(true);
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

        builder.Entity<DoctorAvailability>(entity =>
        {
            entity.ToTable("DoctorAvailabilities", table =>
                table.HasCheckConstraint(
                    "CK_DoctorAvailabilities_ValidRange",
                    "[EndsAt] > [StartsAt]"));
            entity.HasKey(availability => availability.Id);
            entity.Property(availability => availability.StartsAt).HasPrecision(0);
            entity.Property(availability => availability.EndsAt).HasPrecision(0);
            entity.HasIndex(availability => new { availability.DoctorId, availability.StartsAt })
                .IsUnique();
            entity.HasOne(availability => availability.Doctor)
                .WithMany(doctor => doctor.Availabilities)
                .HasForeignKey(availability => availability.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Appointment>(entity =>
        {
            entity.ToTable("Appointments", table =>
            {
                table.HasCheckConstraint(
                    "CK_Appointments_ValidRange",
                    "[EndsAt] > [StartsAt]");
                table.HasCheckConstraint(
                    "CK_Appointments_Cancellation",
                    "([Status] = 1 AND [CancelledAt] IS NOT NULL) OR ([Status] <> 1 AND [CancelledAt] IS NULL)");
            });
            entity.HasKey(appointment => appointment.Id);
            entity.Property(appointment => appointment.PatientUserId)
                .HasMaxLength(450)
                .IsRequired();
            entity.Property(appointment => appointment.StartsAt).HasPrecision(0);
            entity.Property(appointment => appointment.EndsAt).HasPrecision(0);
            entity.Property(appointment => appointment.CreatedAt).HasPrecision(0);
            entity.Property(appointment => appointment.CancelledAt).HasPrecision(0);
            entity.Property(appointment => appointment.CheckedInAt).HasPrecision(0);
            entity.Property(appointment => appointment.ConsultationStartedAt).HasPrecision(0);
            entity.Property(appointment => appointment.CompletedAt).HasPrecision(0);
            entity.Property(appointment => appointment.NoShowAt).HasPrecision(0);
            entity.Property(appointment => appointment.RescheduledAt).HasPrecision(0);
            entity.Property(appointment => appointment.RowVersion).IsRowVersion();
            entity.Property(appointment => appointment.Status).HasConversion<int>();
            entity.HasIndex(appointment => appointment.PatientUserId);
            entity.HasIndex(appointment => new { appointment.DoctorId, appointment.StartsAt })
                .IsUnique()
                .HasFilter("[Status] IN (0, 3, 4)");
            entity.HasIndex(appointment => appointment.AvailabilityId)
                .IsUnique()
                .HasFilter("[Status] IN (0, 3, 4)");
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(appointment => appointment.PatientUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(appointment => appointment.Doctor)
                .WithMany(doctor => doctor.Appointments)
                .HasForeignKey(appointment => appointment.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(appointment => appointment.Specialty)
                .WithMany(specialty => specialty.Appointments)
                .HasForeignKey(appointment => appointment.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(appointment => appointment.Availability)
                .WithMany(availability => availability.Appointments)
                .HasForeignKey(appointment => appointment.AvailabilityId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        builder.Entity<Consultation>(entity =>
        {
            entity.ToTable("Consultations");
            entity.HasKey(consultation => consultation.Id);
            entity.Property(consultation => consultation.PatientUserId).HasMaxLength(450).IsRequired();
            entity.Property(consultation => consultation.Diagnosis).HasMaxLength(2000).IsRequired();
            entity.Property(consultation => consultation.Observations).HasMaxLength(4000).IsRequired();
            entity.Property(consultation => consultation.Instructions).HasMaxLength(4000).IsRequired();
            entity.Property(consultation => consultation.CreatedAt).HasPrecision(0);
            entity.Property(consultation => consultation.UpdatedAt).HasPrecision(0);
            entity.HasIndex(consultation => consultation.AppointmentId).IsUnique();
            entity.HasIndex(consultation => consultation.PatientUserId);
            entity.HasOne(consultation => consultation.Appointment)
                .WithOne(appointment => appointment.Consultation)
                .HasForeignKey<Consultation>(consultation => consultation.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(consultation => consultation.PatientUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Doctor>()
                .WithMany()
                .HasForeignKey(consultation => consultation.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Specialty>()
                .WithMany()
                .HasForeignKey(consultation => consultation.SpecialtyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ArsProvider>(entity =>
        {
            entity.ToTable("ArsProviders");
            entity.HasKey(provider => provider.Id);
            entity.Property(provider => provider.Name).HasMaxLength(120).IsRequired();
            entity.Property(provider => provider.NormalizedName).HasMaxLength(120).IsRequired();
            entity.HasIndex(provider => provider.NormalizedName).IsUnique();
        });

        builder.Entity<ArsPlan>(entity =>
        {
            entity.ToTable("ArsPlans", table => table.HasCheckConstraint(
                "CK_ArsPlans_Coverage",
                "[CoveragePercentage] >= 0 AND [CoveragePercentage] <= 100 AND [Copay] >= 0"));
            entity.HasKey(plan => plan.Id);
            entity.Property(plan => plan.Name).HasMaxLength(120).IsRequired();
            entity.Property(plan => plan.NormalizedName).HasMaxLength(120).IsRequired();
            entity.Property(plan => plan.CoveragePercentage).HasPrecision(5, 2);
            entity.Property(plan => plan.Copay).HasPrecision(12, 2);
            entity.Property(plan => plan.CoverageSummary).HasMaxLength(500);
            entity.Property(plan => plan.SourceUrl).HasMaxLength(500);
            entity.Property(plan => plan.VerifiedAt).HasColumnType("date");
            entity.HasIndex(plan => new { plan.ArsProviderId, plan.NormalizedName }).IsUnique();
            entity.HasOne(plan => plan.ArsProvider)
                .WithMany(provider => provider.Plans)
                .HasForeignKey(plan => plan.ArsProviderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ArsPlanCoverage>(entity =>
        {
            entity.ToTable("ArsPlanCoverages");
            entity.HasKey(coverage => coverage.Id);

            entity.Property(coverage => coverage.Category)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(coverage => coverage.ServiceName)
                .HasMaxLength(160)
                .IsRequired();

            entity.Property(coverage => coverage.CoverageText)
                .HasMaxLength(600)
                .IsRequired();

            entity.Property(coverage => coverage.CoveragePercentage)
                .HasPrecision(5, 2);

            entity.Property(coverage => coverage.LimitAmount)
                .HasPrecision(14, 2);

            entity.Property(coverage => coverage.LimitUnit)
                .HasMaxLength(100);

            entity.Property(coverage => coverage.SourceUrl)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(coverage => coverage.VerifiedAt)
                .HasColumnType("date")
                .IsRequired();

            entity.Property(coverage => coverage.SourceTag)
                .HasMaxLength(80)
                .IsRequired();

            entity.HasIndex(coverage => coverage.ArsPlanId)
                .HasDatabaseName("IX_ArsPlanCoverages_ArsPlanId");

            entity.HasOne(coverage => coverage.ArsPlan)
                .WithMany(plan => plan.Coverages)
                .HasForeignKey(coverage => coverage.ArsPlanId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_ArsPlanCoverages_ArsPlans");
        });

        builder.Entity<PatientInsurance>(entity =>
        {
            entity.ToTable("PatientInsurances");
            entity.HasKey(insurance => insurance.Id);
            entity.Property(insurance => insurance.PatientUserId).HasMaxLength(450).IsRequired();
            entity.Property(insurance => insurance.AffiliateNumber).HasMaxLength(80).IsRequired();
            entity.Property(insurance => insurance.MembershipStatus).HasConversion<int>();
            entity.Property(insurance => insurance.AuthorizationStatus).HasConversion<int>();
            entity.Property(insurance => insurance.CreatedAt).HasPrecision(0);
            entity.Property(insurance => insurance.UpdatedAt).HasPrecision(0);
            entity.HasIndex(insurance => insurance.PatientUserId).IsUnique();
            entity.HasIndex(insurance => new { insurance.ArsPlanId, insurance.AffiliateNumber }).IsUnique();
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(insurance => insurance.PatientUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(insurance => insurance.ArsPlan)
                .WithMany(plan => plan.PatientInsurances)
                .HasForeignKey(insurance => insurance.ArsPlanId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<IdentityRole>().HasData(
            CreateRole("11111111-1111-1111-1111-111111111111", SystemRoles.Paciente),
            CreateRole("22222222-2222-2222-2222-222222222222", SystemRoles.Medico),
            CreateRole("33333333-3333-3333-3333-333333333333", SystemRoles.Administrador),
            CreateRole("44444444-4444-4444-4444-444444444444", SystemRoles.Recepcionista));
    }

    private static IdentityRole CreateRole(string id, string name) => new()
    {
        Id = id,
        Name = name,
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = id
    };
}
