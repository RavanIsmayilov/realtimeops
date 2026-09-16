using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Incidents;

public interface IIncidentService
{
    Task<Result<IncidentDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateIncidentRequest request, CancellationToken cancellationToken);
    Task<Result<IncidentDto>> GetByIdAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken);
    Task<Result<PagedResult<IncidentSummaryDto>>> GetForWorkspaceAsync(Guid workspaceId, Guid userId, IncidentFilterRequest filter, CancellationToken cancellationToken);
    Task<Result<IncidentDto>> UpdateDetailsAsync(Guid incidentId, Guid actorUserId, UpdateIncidentDetailsRequest request, CancellationToken cancellationToken);
    Task<Result<IncidentDto>> ChangeStatusAsync(Guid incidentId, Guid actorUserId, ChangeIncidentStatusRequest request, CancellationToken cancellationToken);
    Task<Result<IncidentDto>> ChangeSeverityAsync(Guid incidentId, Guid actorUserId, ChangeIncidentSeverityRequest request, CancellationToken cancellationToken);
    Task<Result<IncidentDto>> AssignCommanderAsync(Guid incidentId, Guid actorUserId, Guid commanderUserId, CancellationToken cancellationToken);
    Task<Result<IncidentDto>> AddResponderAsync(Guid incidentId, Guid actorUserId, AddResponderRequest request, CancellationToken cancellationToken);
    Task<Result<IncidentDto>> RemoveResponderAsync(Guid incidentId, Guid actorUserId, Guid responderUserId, CancellationToken cancellationToken);
}
