using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class Runbook : Entity, IAuditableEntity, IConcurrentEntity
{
    private readonly List<RunbookStep> _steps = new();

    public Guid WorkspaceId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid? ServiceId { get; private set; }
    public int VersionNumber { get; private set; } = 1;
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public uint Version { get; private set; }

    public IReadOnlyCollection<RunbookStep> Steps => _steps.OrderBy(s => s.SortOrder).ToList().AsReadOnly();

    private Runbook() { }

    public Runbook(Guid workspaceId, string name, string? description, Guid? serviceId)
    {
        WorkspaceId = workspaceId;
        Name = name;
        Description = description;
        ServiceId = serviceId;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public void Update(string name, string? description, Guid? serviceId, bool isActive)
    {
        Name = name;
        Description = description;
        ServiceId = serviceId;
        IsActive = isActive;
        VersionNumber++;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public RunbookStep AddStep(string title, string instructions, bool isRequired, string? defaultOwnerRole, int sortOrder)
    {
        var step = new RunbookStep(Id, title, instructions, isRequired, defaultOwnerRole, sortOrder);
        _steps.Add(step);
        VersionNumber++;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        return step;
    }

    public void RemoveStep(Guid stepId)
    {
        _steps.RemoveAll(s => s.Id == stepId);
        VersionNumber++;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
