using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;

namespace RealtimeOps.Application.Notifications;

public class NotificationQueryService : INotificationQueryService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;

    public NotificationQueryService(IApplicationDbContext db, IWorkspaceAccessService access)
    {
        _db = db;
        _access = access;
    }

    public async Task<Result<IReadOnlyList<NotificationDeliveryDto>>> GetForUserAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);
        var deliveries = await _db.NotificationDeliveries.AsNoTracking()
            .Where(d => d.WorkspaceId == workspaceId && d.RecipientUserId == userId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .Take(200)
            .Select(d => ToDto(d))
            .ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<NotificationDeliveryDto>>(deliveries);
    }

    public async Task<Result<IReadOnlyList<NotificationDeliveryDto>>> GetForIncidentAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireIncidentAccessAsync(incidentId, userId, cancellationToken);
        var deliveries = await _db.NotificationDeliveries.AsNoTracking()
            .Where(d => d.IncidentId == incidentId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .Select(d => ToDto(d))
            .ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<NotificationDeliveryDto>>(deliveries);
    }

    private static NotificationDeliveryDto ToDto(Domain.Entities.NotificationDelivery d) => new(d.Id, d.IncidentId, d.RecipientUserId,
        d.NotificationChannelId, d.EventType, d.Status, d.AttemptCount, d.LastError, d.CreatedAtUtc, d.DeliveredAtUtc);
}
