using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Entities;

public class EscalationPolicy : Entity, IAuditableEntity, IConcurrentEntity
{
    private readonly List<EscalationLevel> _levels = new();

    public Guid WorkspaceId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public IncidentSeverity? AppliesToSeverity { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public uint Version { get; private set; }

    public IReadOnlyCollection<EscalationLevel> Levels => _levels.OrderBy(l => l.Order).ToList().AsReadOnly();

    private EscalationPolicy() { }

    public EscalationPolicy(Guid workspaceId, string name, string? description, IncidentSeverity? appliesToSeverity)
    {
        WorkspaceId = workspaceId;
        Name = name;
        Description = description;
        AppliesToSeverity = appliesToSeverity;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public void Update(string name, string? description, IncidentSeverity? appliesToSeverity, bool isActive)
    {
        Name = name;
        Description = description;
        AppliesToSeverity = appliesToSeverity;
        IsActive = isActive;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public EscalationLevel AddLevel(int order, TimeSpan delay, Guid? targetTeamId, IReadOnlyCollection<WorkspaceRole> targetRoles,
        IReadOnlyCollection<Guid> notificationChannelIds, EscalationRepeatPolicy repeatPolicy)
    {
        var level = new EscalationLevel(Id, order, delay, targetTeamId, targetRoles, notificationChannelIds, repeatPolicy);
        _levels.Add(level);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        return level;
    }

    public void RemoveLevel(Guid levelId)
    {
        _levels.RemoveAll(l => l.Id == levelId);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
