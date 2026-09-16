using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;
using RealtimeOps.Domain.Events;
using RealtimeOps.Domain.Exceptions;
using RealtimeOps.Domain.StateMachines;

namespace RealtimeOps.Domain.Entities;

public class Incident : Entity, IAuditableEntity, IConcurrentEntity
{
    private readonly List<IncidentAffectedService> _affectedServices = new();
    private readonly List<IncidentResponder> _responders = new();

    public Guid WorkspaceId { get; private set; }
    public string IncidentNumber { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public IncidentSeverity Severity { get; private set; }
    public IncidentStatus Status { get; private set; }
    public Guid? IncidentCommanderUserId { get; private set; }
    public string? DetectionSource { get; private set; }
    public string? CustomerImpactSummary { get; private set; }
    public string? InternalSummary { get; private set; }
    public string? ResolutionSummary { get; private set; }
    public string? FinalSummary { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset? DetectedAtUtc { get; private set; }
    public DateTimeOffset? AcknowledgedAtUtc { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public uint Version { get; private set; }
    public long LastEventSequence { get; private set; }

    public IReadOnlyCollection<IncidentAffectedService> AffectedServices => _affectedServices.AsReadOnly();
    public IReadOnlyCollection<IncidentResponder> Responders => _responders.AsReadOnly();

    private Incident() { }

    public static Incident Create(Guid workspaceId, string incidentNumber, string title, string description,
        IncidentSeverity severity, Guid createdByUserId, string? detectionSource, IEnumerable<Guid> affectedServiceIds,
        DateTimeOffset? detectedAtUtc)
    {
        var now = DateTimeOffset.UtcNow;
        var incident = new Incident
        {
            WorkspaceId = workspaceId,
            IncidentNumber = incidentNumber,
            Title = title,
            Description = description,
            Severity = severity,
            Status = IncidentStatus.Reported,
            CreatedByUserId = createdByUserId,
            DetectionSource = detectionSource,
            StartedAtUtc = now,
            DetectedAtUtc = detectedAtUtc ?? now,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        foreach (var serviceId in affectedServiceIds.Distinct())
            incident._affectedServices.Add(new IncidentAffectedService(incident.Id, serviceId));

        incident.AddDomainEvent(new IncidentCreatedDomainEvent(incident.Id, workspaceId, createdByUserId, now));
        return incident;
    }

    public long NextEventSequence()
    {
        LastEventSequence++;
        return LastEventSequence;
    }

    public void ChangeStatus(IncidentStatus newStatus, Guid actorUserId, string? resolutionSummary = null,
        string? finalSummary = null, string? cancellationReason = null)
    {
        if (!IncidentStateMachine.CanTransition(Status, newStatus))
            throw new InvalidIncidentTransitionException(Status.ToString(), newStatus.ToString());

        if (IncidentStateMachine.RequiresResolutionSummary(newStatus) && string.IsNullOrWhiteSpace(resolutionSummary))
            throw new DomainException("A resolution summary is required to resolve an incident.");

        if (IncidentStateMachine.RequiresFinalSummary(newStatus) && string.IsNullOrWhiteSpace(finalSummary))
            throw new DomainException("A final summary is required to close an incident.");

        if (IncidentStateMachine.RequiresCancellationReason(newStatus) && string.IsNullOrWhiteSpace(cancellationReason))
            throw new DomainException("A reason is required to cancel an incident.");

        var previousStatus = Status;
        var isReopen = IncidentStateMachine.IsReopen(previousStatus, newStatus);
        Status = newStatus;
        var now = DateTimeOffset.UtcNow;
        UpdatedAtUtc = now;

        if (AcknowledgedAtUtc is null && newStatus != IncidentStatus.Reported)
            AcknowledgedAtUtc = now;

        switch (newStatus)
        {
            case IncidentStatus.Resolved:
                ResolutionSummary = resolutionSummary;
                ResolvedAtUtc = now;
                AddDomainEvent(new IncidentResolvedDomainEvent(Id, WorkspaceId, now));
                break;
            case IncidentStatus.Closed:
                FinalSummary = finalSummary;
                ClosedAtUtc = now;
                AddDomainEvent(new IncidentClosedDomainEvent(Id, WorkspaceId, now));
                break;
            case IncidentStatus.Cancelled:
                CancellationReason = cancellationReason;
                break;
        }

        if (isReopen)
        {
            ResolvedAtUtc = null;
            ClosedAtUtc = null;
            AddDomainEvent(new IncidentReopenedDomainEvent(Id, WorkspaceId, now));
        }

        AddDomainEvent(new IncidentStatusChangedDomainEvent(Id, WorkspaceId, previousStatus, newStatus, actorUserId, now));
    }

    public void ChangeSeverity(IncidentSeverity newSeverity, Guid actorUserId)
    {
        if (Severity == newSeverity) return;
        var previous = Severity;
        Severity = newSeverity;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        AddDomainEvent(new IncidentSeverityChangedDomainEvent(Id, WorkspaceId, previous, newSeverity, actorUserId, UpdatedAtUtc));
    }

    public void UpdateDetails(string title, string description, string? customerImpactSummary, string? internalSummary)
    {
        Title = title;
        Description = description;
        CustomerImpactSummary = customerImpactSummary;
        InternalSummary = internalSummary;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void AssignCommander(Guid userId)
    {
        IncidentCommanderUserId = userId;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        AddDomainEvent(new IncidentCommanderAssignedDomainEvent(Id, WorkspaceId, userId, UpdatedAtUtc));
    }

    public IncidentResponder AddResponder(Guid userId, ResponderRole role)
    {
        var existing = _responders.FirstOrDefault(r => r.UserId == userId);
        if (existing is not null)
        {
            existing.ChangeRole(role);
            return existing;
        }

        var responder = new IncidentResponder(Id, userId, role);
        _responders.Add(responder);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        AddDomainEvent(new ResponderJoinedDomainEvent(Id, WorkspaceId, userId, role, UpdatedAtUtc));
        return responder;
    }

    public void RemoveResponder(Guid userId)
    {
        var responder = _responders.FirstOrDefault(r => r.UserId == userId);
        if (responder is null) return;
        _responders.Remove(responder);
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        AddDomainEvent(new ResponderLeftDomainEvent(Id, WorkspaceId, userId, UpdatedAtUtc));
    }

    public void SetAffectedServices(IEnumerable<Guid> serviceIds)
    {
        _affectedServices.Clear();
        foreach (var serviceId in serviceIds.Distinct())
            _affectedServices.Add(new IncidentAffectedService(Id, serviceId));
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
