using NERQIA.Application.Notifications;
using NERQIA.Infrastructure.Identity;

namespace NERQIA.Api.Notifications;

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/notifications/dispatch", async (
                INotificationService service,
                CancellationToken cancellationToken) =>
                Results.Ok(await service.DispatchPendingAsync(cancellationToken)))
            .RequireAuthorization(policy => policy.RequireRole(SystemRoles.Administrador))
            .WithTags("Notification automation")
            .Produces<NotificationDispatchSummary>();

        return endpoints;
    }
}
