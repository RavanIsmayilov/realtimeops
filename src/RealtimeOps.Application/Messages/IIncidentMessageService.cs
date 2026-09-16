using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Messages;

public interface IIncidentMessageService
{
    Task<Result<CursorPageResult<IncidentMessageDto>>> GetForIncidentAsync(Guid incidentId, Guid userId, CursorPageRequest request, CancellationToken cancellationToken);
    Task<Result<IncidentMessageDto>> CreateAsync(Guid incidentId, Guid actorUserId, CreateMessageRequest request, CancellationToken cancellationToken);
    Task<Result<IncidentMessageDto>> EditAsync(Guid messageId, Guid actorUserId, EditMessageRequest request, CancellationToken cancellationToken);
    Task<Result> DeleteAsync(Guid messageId, Guid actorUserId, CancellationToken cancellationToken);
}
