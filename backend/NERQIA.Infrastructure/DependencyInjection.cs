using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NERQIA.Application.Authentication;
using NERQIA.Application.Appointments;
using NERQIA.Application.Administration;
using NERQIA.Application.Clinical;
using NERQIA.Application.Insurance;
using NERQIA.Application.MedicalCatalog;
using NERQIA.Infrastructure.Administration;
using NERQIA.Infrastructure.Authentication;
using NERQIA.Infrastructure.Appointments;
using NERQIA.Infrastructure.Clinical;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;
using NERQIA.Infrastructure.Insurance;
using NERQIA.Infrastructure.MedicalCatalog;

namespace NERQIA.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection must be configured.");
        }

        services.AddDbContext<NerqiaDbContext>(options =>
            options.UseSqlServer(connectionString));

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = AuthenticationConstants.PasswordMinimumLength;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole>()
            .AddSignInManager()
            .AddEntityFrameworkStores<NerqiaDbContext>();

        services
            .AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer), "Jwt:Issuer is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.Audience), "Jwt:Audience is required.")
            .Validate(options => options.Key?.Length >= 32, "Jwt:Key must contain at least 32 characters.")
            .Validate(options => options.AccessTokenMinutes is >= 5 and <= 60,
                "Jwt:AccessTokenMinutes must be between 5 and 60.")
            .ValidateOnStart();
        services.AddScoped<JwtTokenFactory>();
services.AddScoped<IAuthenticationService, IdentityAuthenticationService>();
        services.AddScoped<IMedicalCatalogService, MedicalCatalogService>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IClinicalService, ClinicalService>();
        services.AddScoped<IInsuranceService, InsuranceService>();
        services.AddScoped<IAdministrationService, AdministrationService>();
return services;
    }
}
