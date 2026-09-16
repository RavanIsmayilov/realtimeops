using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Services;

public sealed record ServiceDto(Guid Id, string Name, string? Description, Guid? OwningTeamId, ServiceCriticality Criticality,
    string? RepositoryUrl, string? DocumentationUrl, string? RunbookUrl, bool IsActive,
    IReadOnlyList<Guid> DependsOnServiceIds, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);

public sealed record CreateServiceRequest(string Name, string? Description, Guid? OwningTeamId, ServiceCriticality Criticality,
    string? RepositoryUrl, string? DocumentationUrl, string? RunbookUrl);

public sealed record UpdateServiceRequest(string Name, string? Description, Guid? OwningTeamId, ServiceCriticality Criticality,
    string? RepositoryUrl, string? DocumentationUrl, string? RunbookUrl, bool IsActive, IReadOnlyList<Guid> DependsOnServiceIds);
