using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Runbooks;

public interface IRunbookService
{
    Task<Result<IReadOnlyList<RunbookDto>>> GetAllAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
    Task<Result<RunbookDto>> GetByIdAsync(Guid workspaceId, Guid runbookId, Guid userId, CancellationToken cancellationToken);
    Task<Result<RunbookDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateRunbookRequest request, CancellationToken cancellationToken);
    Task<Result<RunbookDto>> UpdateAsync(Guid workspaceId, Guid runbookId, Guid actorUserId, UpdateRunbookRequest request, CancellationToken cancellationToken);
}

public interface IIncidentRunbookService
{
    Task<Result<IReadOnlyList<IncidentRunbookDto>>> GetForIncidentAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken);
    Task<Result<IncidentRunbookDto>> AttachAsync(Guid incidentId, Guid actorUserId, Guid runbookId, CancellationToken cancellationToken);
    Task<Result<IncidentRunbookDto>> AssignStepAsync(Guid incidentRunbookStepId, Guid actorUserId, Guid? assigneeUserId, CancellationToken cancellationToken);
    Task<Result<IncidentRunbookDto>> ChangeStepStateAsync(Guid incidentRunbookStepId, Guid actorUserId, ChangeRunbookStepStateRequest request, CancellationToken cancellationToken);
}
