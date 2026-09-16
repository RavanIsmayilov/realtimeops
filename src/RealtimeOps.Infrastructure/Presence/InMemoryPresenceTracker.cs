using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Infrastructure.Presence;

public class PresenceOptions
{
    public int TimeoutSeconds { get; set; } = 90;
}

public class InMemoryPresenceTracker : IPresenceTracker
{
    private sealed record Entry(Guid WorkspaceId, Guid UserId, Guid? CurrentIncidentId, DateTimeOffset LastSeenAtUtc);

    private readonly ConcurrentDictionary<Guid, Entry> _entries = new();
    private readonly PresenceOptions _options;

    public InMemoryPresenceTracker(IOptions<PresenceOptions> options) => _options = options.Value;

    public void Touch(Guid workspaceId, Guid userId, Guid? currentIncidentId) =>
        _entries[userId] = new Entry(workspaceId, userId, currentIncidentId, DateTimeOffset.UtcNow);

    public void Remove(Guid workspaceId, Guid userId) => _entries.TryRemove(userId, out _);

    public IReadOnlyList<PresenceInfo> GetOnlineForIncident(Guid incidentId)
    {
        var cutoff = DateTimeOffset.UtcNow.AddSeconds(-_options.TimeoutSeconds);
        return _entries.Values
            .Where(e => e.CurrentIncidentId == incidentId && e.LastSeenAtUtc >= cutoff)
            .Select(e => new PresenceInfo(e.UserId, e.CurrentIncidentId, e.LastSeenAtUtc))
            .ToList();
    }

    public IReadOnlyList<PresenceInfo> GetOnlineForWorkspace(Guid workspaceId)
    {
        var cutoff = DateTimeOffset.UtcNow.AddSeconds(-_options.TimeoutSeconds);
        return _entries.Values
            .Where(e => e.WorkspaceId == workspaceId && e.LastSeenAtUtc >= cutoff)
            .Select(e => new PresenceInfo(e.UserId, e.CurrentIncidentId, e.LastSeenAtUtc))
            .ToList();
    }

    public void PruneExpired(TimeSpan maxAge)
    {
        var cutoff = DateTimeOffset.UtcNow.Subtract(maxAge);
        foreach (var (userId, entry) in _entries)
        {
            if (entry.LastSeenAtUtc < cutoff) _entries.TryRemove(userId, out _);
        }
    }
}
