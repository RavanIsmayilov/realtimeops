using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;
using RealtimeOps.Domain.ValueObjects;

namespace RealtimeOps.Domain.Entities;

public class Service : Entity, IAuditableEntity, IConcurrentEntity
{
    private readonly List<ServiceDependency> _dependencies = new();

    public Guid WorkspaceId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid? OwningTeamId { get; private set; }
    public ServiceCriticality Criticality { get; private set; }
    public string? RepositoryUrl { get; private set; }
    public string? DocumentationUrl { get; private set; }
    public string? RunbookUrl { get; private set; }
    public bool IsActive { get; private set; } = true;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public uint Version { get; private set; }

    public IReadOnlyCollection<ServiceDependency> Dependencies => _dependencies.AsReadOnly();

    private Service() { }

    public Service(Guid workspaceId, string name, string? description, Guid? owningTeamId, ServiceCriticality criticality)
    {
        WorkspaceId = workspaceId;
        Name = name;
        Description = description;
        OwningTeamId = owningTeamId;
        Criticality = criticality;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public void Update(string name, string? description, Guid? owningTeamId, ServiceCriticality criticality,
        string? repositoryUrl, string? documentationUrl, string? runbookUrl, bool isActive)
    {
        Name = name;
        Description = description;
        OwningTeamId = owningTeamId;
        Criticality = criticality;
        RepositoryUrl = ValidateOptionalUrl(repositoryUrl);
        DocumentationUrl = ValidateOptionalUrl(documentationUrl);
        RunbookUrl = ValidateOptionalUrl(runbookUrl);
        IsActive = isActive;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    private static string? ValidateOptionalUrl(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : HttpUrl.Create(value).Value;

    public void AddDependency(Guid dependsOnServiceId)
    {
        if (dependsOnServiceId == Id) throw new InvalidOperationException("A service cannot depend on itself.");
        if (_dependencies.Any(d => d.DependsOnServiceId == dependsOnServiceId)) return;
        _dependencies.Add(new ServiceDependency(Id, dependsOnServiceId));
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void RemoveDependency(Guid dependsOnServiceId)
    {
        _dependencies.RemoveAll(d => d.DependsOnServiceId == dependsOnServiceId);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
