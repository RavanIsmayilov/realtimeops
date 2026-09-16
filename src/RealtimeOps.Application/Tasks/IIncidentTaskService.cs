using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Tasks;

public interface IIncidentTaskService
{
    Task<Result<IReadOnlyList<IncidentTaskDto>>> GetForIncidentAsync(Guid incidentId, Guid userId, TaskFilterRequest filter, CancellationToken cancellationToken);
    Task<Result<IncidentTaskDto>> CreateAsync(Guid incidentId, Guid actorUserId, CreateIncidentTaskRequest request, CancellationToken cancellationToken);
    Task<Result<IncidentTaskDto>> UpdateAsync(Guid taskId, Guid actorUserId, UpdateIncidentTaskRequest request, CancellationToken cancellationToken);
    Task<Result<IncidentTaskDto>> AssignAsync(Guid taskId, Guid actorUserId, Guid? assigneeUserId, CancellationToken cancellationToken);
    Task<Result<IncidentTaskDto>> ChangeStatusAsync(Guid taskId, Guid actorUserId, ChangeTaskStatusRequest request, CancellationToken cancellationToken);
}
