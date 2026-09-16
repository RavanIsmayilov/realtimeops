using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;

namespace RealtimeOps.Application.Audit;

public class AuditQueryService : IAuditQueryService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;

    public AuditQueryService(IApplicationDbContext db, IWorkspaceAccessService access)
    {
        _db = db;
        _access = access;
    }

    public async Task<Result<PagedResult<AuditLogDto>>> GetForWorkspaceAsync(Guid workspaceId, Guid userId, AuditLogFilterRequest filter, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, userId, Permission.ManageWorkspace, cancellationToken);

        var query = _db.AuditLogs.AsNoTracking().Where(a => a.WorkspaceId == workspaceId);
        if (!string.IsNullOrWhiteSpace(filter.EntityType)) query = query.Where(a => a.EntityType == filter.EntityType);
        if (filter.ActorUserId.HasValue) query = query.Where(a => a.ActorUserId == filter.ActorUserId.Value);
        if (filter.FromUtc.HasValue) query = query.Where(a => a.CreatedAtUtc >= filter.FromUtc.Value);
        if (filter.ToUtc.HasValue) query = query.Where(a => a.CreatedAtUtc <= filter.ToUtc.Value);

        var total = await query.CountAsync(cancellationToken);
        var page = Math.Max(filter.Page, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);

        var items = await (
            from a in query.OrderByDescending(a => a.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize)
            join u in _db.Users.AsNoTracking() on a.ActorUserId equals u.Id into users
            from u in users.DefaultIfEmpty()
            select new AuditLogDto(a.Id, a.ActorUserId, u != null ? u.DisplayName : null, a.Action, a.EntityType, a.EntityId, a.RequestId, a.MetadataJson, a.CreatedAtUtc)
        ).ToListAsync(cancellationToken);

        return Result.Success(new PagedResult<AuditLogDto>(items, page, pageSize, total));
    }
}
