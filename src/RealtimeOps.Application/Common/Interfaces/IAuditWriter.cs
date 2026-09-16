namespace RealtimeOps.Application.Common.Interfaces;

public interface IAuditWriter
{
    void Record(Guid workspaceId, string action, string entityType, Guid entityId, object? metadata = null);
}
