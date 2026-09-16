using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Events;

namespace RealtimeOps.Domain.Entities;

public class IncidentRunbook : Entity
{
    private readonly List<IncidentRunbookStep> _steps = new();

    public Guid IncidentId { get; private set; }
    public Guid WorkspaceId { get; private set; }
    public Guid SourceRunbookId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int SourceVersionNumber { get; private set; }
    public Guid AttachedByUserId { get; private set; }
    public DateTimeOffset AttachedAtUtc { get; private set; }

    public IReadOnlyCollection<IncidentRunbookStep> Steps => _steps.OrderBy(s => s.SortOrder).ToList().AsReadOnly();

    public double ProgressPercentage
    {
        get
        {
            if (_steps.Count == 0) return 0;
            var completedOrSkipped = _steps.Count(s => s.State is Enums.RunbookStepState.Completed or Enums.RunbookStepState.Skipped);
            return Math.Round(completedOrSkipped * 100.0 / _steps.Count, 1);
        }
    }

    private IncidentRunbook() { }

    public static IncidentRunbook AttachFrom(Runbook runbook, Guid incidentId, Guid attachedByUserId)
    {
        var now = DateTimeOffset.UtcNow;
        var snapshot = new IncidentRunbook
        {
            IncidentId = incidentId,
            WorkspaceId = runbook.WorkspaceId,
            SourceRunbookId = runbook.Id,
            Name = runbook.Name,
            Description = runbook.Description,
            SourceVersionNumber = runbook.VersionNumber,
            AttachedByUserId = attachedByUserId,
            AttachedAtUtc = now
        };

        foreach (var step in runbook.Steps.OrderBy(s => s.SortOrder))
        {
            snapshot._steps.Add(new IncidentRunbookStep(snapshot.Id, step.Title, step.Instructions,
                step.IsRequired, step.DefaultOwnerRole, step.SortOrder));
        }

        snapshot.AddDomainEvent(new RunbookAttachedDomainEvent(snapshot.Id, incidentId, runbook.WorkspaceId, now));
        return snapshot;
    }
}
