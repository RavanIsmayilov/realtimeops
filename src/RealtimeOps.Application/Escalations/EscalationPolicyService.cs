using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Application.Escalations;

public class EscalationPolicyService : IEscalationPolicyService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly IAuditWriter _audit;
    private readonly IEscalationExecutor _executor;

    public EscalationPolicyService(IApplicationDbContext db, IWorkspaceAccessService access, IAuditWriter audit, IEscalationExecutor executor)
    {
        _db = db;
        _access = access;
        _audit = audit;
        _executor = executor;
    }

    public async Task<Result<IReadOnlyList<EscalationPolicyDto>>> GetAllAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);
        var policies = await _db.EscalationPolicies.AsNoTracking().Include(p => p.Levels)
            .Where(p => p.WorkspaceId == workspaceId).ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<EscalationPolicyDto>>(policies.Select(ToDto).ToList());
    }

    public async Task<Result<EscalationPolicyDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateEscalationPolicyRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageEscalationPolicies, cancellationToken);

        var policy = new EscalationPolicy(workspaceId, request.Name, request.Description, request.AppliesToSeverity);
        foreach (var level in request.Levels.OrderBy(l => l.Order))
            policy.AddLevel(level.Order, TimeSpan.FromMinutes(level.DelayMinutes), level.TargetTeamId, level.TargetRoles, level.NotificationChannelIds, level.RepeatPolicy);

        _db.EscalationPolicies.Add(policy);
        _audit.Record(workspaceId, "EscalationPolicyCreated", nameof(EscalationPolicy), policy.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(policy));
    }

    public async Task<Result<EscalationPolicyDto>> UpdateAsync(Guid workspaceId, Guid policyId, Guid actorUserId, UpdateEscalationPolicyRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageEscalationPolicies, cancellationToken);

        var policy = await _db.EscalationPolicies.Include(p => p.Levels).FirstOrDefaultAsync(p => p.Id == policyId && p.WorkspaceId == workspaceId, cancellationToken);
        if (policy is null) return Result.Failure<EscalationPolicyDto>(Error.NotFound("Escalation policy not found."));

        policy.Update(request.Name, request.Description, request.AppliesToSeverity, request.IsActive);
        foreach (var level in policy.Levels.ToList()) policy.RemoveLevel(level.Id);
        foreach (var level in request.Levels.OrderBy(l => l.Order))
            policy.AddLevel(level.Order, TimeSpan.FromMinutes(level.DelayMinutes), level.TargetTeamId, level.TargetRoles, level.NotificationChannelIds, level.RepeatPolicy);

        _audit.Record(workspaceId, "EscalationPolicyUpdated", nameof(EscalationPolicy), policy.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(policy));
    }

    public async Task<Result<IReadOnlyList<EscalationHistoryEntryDto>>> GetHistoryForIncidentAsync(Guid incidentId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireIncidentAccessAsync(incidentId, userId, cancellationToken);
        var history = await _db.EscalationOccurrences.AsNoTracking()
            .Where(o => o.IncidentId == incidentId)
            .OrderBy(o => o.DueAtUtc)
            .Select(o => new EscalationHistoryEntryDto(o.Id, o.LevelOrder, o.RepeatIndex, o.DueAtUtc, o.Status.ToString(), o.TriggeredAtUtc))
            .ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<EscalationHistoryEntryDto>>(history);
    }

    public async Task<Result> TriggerManualEscalationAsync(Guid incidentId, Guid actorUserId, Guid escalationLevelId, CancellationToken cancellationToken)
    {
        var incident = await _db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);
        if (incident is null) return Result.Failure(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ManageIncidentLifecycle, cancellationToken);

        var level = await _db.EscalationLevels.AsNoTracking().FirstOrDefaultAsync(l => l.Id == escalationLevelId, cancellationToken);
        if (level is null) return Result.Failure(Error.NotFound("Escalation level not found."));

        var occurrence = new EscalationOccurrence(incidentId, incident.WorkspaceId, level.EscalationPolicyId, level.Id, level.Order, 0, DateTimeOffset.UtcNow);
        _db.EscalationOccurrences.Add(occurrence);
        await _db.SaveChangesAsync(cancellationToken);

        await _executor.ExecuteAsync(occurrence.Id, cancellationToken);
        return Result.Success();
    }

    private static EscalationPolicyDto ToDto(EscalationPolicy p) => new(p.Id, p.Name, p.Description, p.AppliesToSeverity, p.IsActive,
        p.Levels.Select(l => new EscalationLevelDto(l.Id, l.Order, l.Delay, l.TargetTeamId, l.TargetRoles.ToList(), l.NotificationChannelIds.ToList(), l.RepeatPolicy)).ToList());
}
