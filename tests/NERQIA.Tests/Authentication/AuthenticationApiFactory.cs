using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;
using NERQIA.Domain.Entities;

namespace NERQIA.Tests.Authentication;

public sealed class AuthenticationApiFactory : WebApplicationFactory<Program>
{
    private readonly string databaseName = $"nerqia-auth-tests-{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "NERQIA-test-key-with-at-least-32-characters",
                ["Jwt:Issuer"] = "NERQIA.Tests",
                ["Jwt:Audience"] = "NERQIA.Tests.Client",
                ["Jwt:AccessTokenMinutes"] = "10"
            }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<NerqiaDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<NerqiaDbContext>>();
            services.AddDbContext<NerqiaDbContext>(options =>
                options.UseInMemoryDatabase(databaseName));
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<NerqiaDbContext>()
            .Database.EnsureCreated();
        return host;
    }

    public async Task<string> CreateUserAsync(string email, string password, string role)
    {
        using var scope = Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            FirstName = "Usuario",
            LastName = "Prueba",
            Email = email,
            UserName = email
        };

        var creation = await userManager.CreateAsync(user, password);
        Assert.That(creation.Succeeded, Is.True, JoinErrors(creation.Errors));

        var roleAssignment = await userManager.AddToRoleAsync(user, role);
        Assert.That(roleAssignment.Succeeded, Is.True, JoinErrors(roleAssignment.Errors));

        if (role == SystemRoles.Medico)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<NerqiaDbContext>();
            dbContext.Doctors.Add(new Doctor
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                IsActive = true
            });
            await dbContext.SaveChangesAsync();
        }

        return user.Id;
    }

    private static string JoinErrors(IEnumerable<IdentityError> errors) =>
        string.Join("; ", errors.Select(error => $"{error.Code}: {error.Description}"));
}
