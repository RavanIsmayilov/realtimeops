using RealtimeOps.Application.Common.Models;

namespace RealtimeOps.Application.Escalations;

public interface IEscalationPolicyService
{
    Task<Result<IReadOnlyList<EscalationPolicyDto>>> GetAllAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken);
    Task<Result<EscalationPolicyDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateEscalationPolicyRequest request, CancellationToken cancellationToken);
    Task<Result<EscalationPolicyDto>> UpdateAsync(Guid workspaceId, Guid policyId, Guid actorUserId, UpdateEscalationPolicyRequest request, CancellationToken cancellationToken);
    Task<Result<IReadOnlyList<EscalationHistoryEntryDto>>> GetHistoryForIncidentAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken);
    Task<Result> TriggerManualEscalationAsync(Guid incidentId, Guid actorUserId, Guid escalationLevelId, CancellationToken cancellationToken);
}
