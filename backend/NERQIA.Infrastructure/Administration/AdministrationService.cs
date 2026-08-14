using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NERQIA.Application.Administration;
using NERQIA.Domain.Entities;
using NERQIA.Infrastructure.Data;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Infrastructure.Administration;

public sealed class AdministrationService(
    NerqiaDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    TimeProvider timeProvider) : IAdministrationService
{
    public async Task<AdminDashboardSummary> GetDashboardAsync(
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var localStart = DateTime.SpecifyKind(today.ToDateTime(TimeOnly.MinValue), DateTimeKind.Unspecified);
        var offset = timeProvider.LocalTimeZone.GetUtcOffset(localStart);
        var from = new DateTimeOffset(localStart, offset);
        var to = from.AddDays(1);

        var patientRoleId = await dbContext.Roles
            .Where(role => role.Name == SystemRoles.Paciente)
            .Select(role => role.Id)
            .SingleAsync(cancellationToken);

        return new AdminDashboardSummary(
            await dbContext.UserRoles
                .Where(link => link.RoleId == patientRoleId)
                .Join(dbContext.Users.Where(user => user.IsActive), link => link.UserId, user => user.Id, (_, _) => 1)
                .CountAsync(cancellationToken),
            await dbContext.Doctors.CountAsync(doctor => doctor.IsActive, cancellationToken),
            await dbContext.Specialties.CountAsync(specialty => specialty.IsActive, cancellationToken),
            await dbContext.Appointments.CountAsync(
                appointment => appointment.StartsAt >= from && appointment.StartsAt < to,
                cancellationToken),
            await dbContext.Users.CountAsync(user => user.IsActive, cancellationToken),
            await dbContext.ArsPlans.CountAsync(
                plan => plan.IsActive && plan.ArsProvider.IsActive,
                cancellationToken));
    }

    public async Task<IReadOnlyCollection<AdminUserSummary>> GetUsersAsync(
        string? role,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Users.AsNoTracking();
        var normalizedSearch = search?.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(user =>
                user.FirstName.Contains(normalizedSearch)
                || user.LastName.Contains(normalizedSearch)
                || user.Email!.Contains(normalizedSearch));
        }

        var users = await query.OrderBy(user => user.FirstName).ThenBy(user => user.LastName).ToListAsync(cancellationToken);
        var summaries = new List<AdminUserSummary>();
        foreach (var user in users)
        {
            var userRoles = await userManager.GetRolesAsync(user);
            var userRole = userRoles.SingleOrDefault(SystemRoles.All.Contains);
            if (userRole is null || (!string.IsNullOrWhiteSpace(role) && !string.Equals(userRole, role, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }
            summaries.Add(ToSummary(user, userRole));
        }
        return summaries;
    }

    public async Task<AdministrationResult<AdminUserSummary>> CreateStaffUserAsync(
        CreateStaffUserRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Role is not (SystemRoles.Recepcionista or SystemRoles.Administrador))
        {
            return AdministrationResult<AdminUserSummary>.Failure("invalid_role");
        }
        if (await userManager.FindByEmailAsync(request.Email.Trim()) is not null)
        {
            return AdministrationResult<AdminUserSummary>.Failure("duplicate_email");
        }

        var user = new ApplicationUser
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            UserName = request.Email.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            IsActive = true
        };
        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            return AdministrationResult<AdminUserSummary>.Failure(
                created.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal))
                    ? "invalid_password"
                    : "create_failed");
        }

        var roleAdded = await userManager.AddToRoleAsync(user, request.Role);
        if (!roleAdded.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return AdministrationResult<AdminUserSummary>.Failure("create_failed");
        }

        return AdministrationResult<AdminUserSummary>.Success(ToSummary(user, request.Role));
    }

    public async Task<AdministrationResult<AdminUserSummary>> SetUserActiveAsync(
        string actorUserId,
        string userId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (actorUserId == userId && !isActive)
        {
            return AdministrationResult<AdminUserSummary>.Failure("self_deactivation");
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return AdministrationResult<AdminUserSummary>.Failure("not_found");
        }
        var roles = await userManager.GetRolesAsync(user);
        var role = roles.SingleOrDefault(SystemRoles.All.Contains);
        if (role is null)
        {
            return AdministrationResult<AdminUserSummary>.Failure("not_found");
        }

        if (!isActive && role == SystemRoles.Administrador)
        {
            var activeAdministratorIds = await dbContext.UserRoles
                .Join(dbContext.Roles.Where(item => item.Name == SystemRoles.Administrador), link => link.RoleId, item => item.Id, (link, _) => link.UserId)
                .Join(dbContext.Users.Where(item => item.IsActive), id => id, item => item.Id, (_, item) => item.Id)
                .CountAsync(cancellationToken);
            if (activeAdministratorIds <= 1)
            {
                return AdministrationResult<AdminUserSummary>.Failure("last_administrator");
            }
        }

        user.IsActive = isActive;
        var updated = await userManager.UpdateAsync(user);
        if (!updated.Succeeded)
        {
            return AdministrationResult<AdminUserSummary>.Failure("update_failed");
        }

        if (!isActive)
        {
            await userManager.UpdateSecurityStampAsync(user);
        }
        return AdministrationResult<AdminUserSummary>.Success(ToSummary(user, role));
    }

    private static AdminUserSummary ToSummary(ApplicationUser user, string role) => new(
        user.Id,
        user.FirstName,
        user.LastName,
        user.Email!,
        user.PhoneNumber,
        role,
        user.IsActive);
}
