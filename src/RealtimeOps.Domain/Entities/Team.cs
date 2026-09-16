using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class Team : Entity, IAuditableEntity, IConcurrentEntity
{
    private readonly List<TeamMember> _members = new();

    public Guid WorkspaceId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid? TeamLeadUserId { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public uint Version { get; private set; }

    public IReadOnlyCollection<TeamMember> Members => _members.AsReadOnly();

    private Team() { }

    public Team(Guid workspaceId, string name, string? description)
    {
        WorkspaceId = workspaceId;
        Name = name;
        Description = description;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public void Update(string name, string? description, Guid? teamLeadUserId, bool isActive)
    {
        Name = name;
        Description = description;
        TeamLeadUserId = teamLeadUserId;
        IsActive = isActive;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void AddMember(Guid userId)
    {
        if (_members.Any(m => m.UserId == userId)) return;
        _members.Add(new TeamMember(Id, userId));
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void RemoveMember(Guid userId)
    {
        _members.RemoveAll(m => m.UserId == userId);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
