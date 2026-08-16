namespace NERQIA.Application.Administration;

public interface IAdministrationService
{
    Task<AdminDashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<AdminUserSummary>> GetUsersAsync(string? role, string? search, CancellationToken cancellationToken = default);

    Task<AdministrationResult<AdminUserSummary>> CreateStaffUserAsync(CreateStaffUserRequest request, CancellationToken cancellationToken = default);

    Task<AdministrationResult<AdminUserSummary>> UpdateUserAsync(
        string actorUserId,
        string userId,
        UpdateAdminUserRequest request,
        CancellationToken cancellationToken = default);

    Task<AdministrationResult<AdminUserSummary>> SetUserActiveAsync(string actorUserId, string userId, bool isActive, CancellationToken cancellationToken = default);

    Task<AdministrationResult<bool>> DeleteUserAsync(
        string actorUserId,
        string userId,
        CancellationToken cancellationToken = default);
}
