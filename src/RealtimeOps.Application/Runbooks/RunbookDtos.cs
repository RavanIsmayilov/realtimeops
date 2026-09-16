using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Runbooks;

public sealed record RunbookStepDto(Guid Id, string Title, string Instructions, bool IsRequired, string? DefaultOwnerRole, int SortOrder);

public sealed record RunbookDto(Guid Id, string Name, string? Description, Guid? ServiceId, int VersionNumber, bool IsActive, IReadOnlyList<RunbookStepDto> Steps);

public sealed record CreateRunbookStepRequest(string Title, string Instructions, bool IsRequired, string? DefaultOwnerRole, int SortOrder);

public sealed record CreateRunbookRequest(string Name, string? Description, Guid? ServiceId, IReadOnlyList<CreateRunbookStepRequest> Steps);

public sealed record UpdateRunbookRequest(string Name, string? Description, Guid? ServiceId, bool IsActive, IReadOnlyList<CreateRunbookStepRequest> Steps);

public sealed record IncidentRunbookStepDto(Guid Id, string Title, string Instructions, bool IsRequired, string? DefaultOwnerRole,
    int SortOrder, RunbookStepState State, Guid? AssigneeUserId, string? SkipReason, DateTimeOffset? StartedAtUtc, DateTimeOffset? CompletedAtUtc);

public sealed record IncidentRunbookDto(Guid Id, Guid IncidentId, Guid SourceRunbookId, string Name, string? Description,
    int SourceVersionNumber, double ProgressPercentage, IReadOnlyList<IncidentRunbookStepDto> Steps);

public sealed record ChangeRunbookStepStateRequest(RunbookStepState State, string? Reason);
