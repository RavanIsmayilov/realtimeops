namespace RealtimeOps.Application.Common.Interfaces;

public sealed record PresenceInfo(Guid UserId, Guid? CurrentIncidentId, DateTimeOffset LastSeenAtUtc);

public interface IPresenceTracker
{
    void Touch(Guid workspaceId, Guid userId, Guid? currentIncidentId);
    void Remove(Guid workspaceId, Guid userId);
    IReadOnlyList<PresenceInfo> GetOnlineForIncident(Guid incidentId);
    IReadOnlyList<PresenceInfo> GetOnlineForWorkspace(Guid workspaceId);
}
