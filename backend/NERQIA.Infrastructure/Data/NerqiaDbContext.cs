using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Infrastructure.Data;

public sealed class NerqiaDbContext(
    DbContextOptions<NerqiaDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole, string>(options)
{
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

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
