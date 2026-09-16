using System.Text.Json;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Infrastructure.Persistence;

namespace RealtimeOps.Infrastructure.Audit;

public class AuditWriter : IAuditWriter
{
    private readonly AppDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public AuditWriter(AppDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public void Record(Guid workspaceId, string action, string entityType, Guid entityId, object? metadata = null)
    {
        var metadataJson = metadata is null ? "{}" : JsonSerializer.Serialize(metadata);
        _db.AuditLogs.Add(new AuditLog(workspaceId, _currentUser.UserId, action, entityType, entityId, _currentUser.RequestId, metadataJson));
    }
}
