using Microsoft.EntityFrameworkCore;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<User> Users { get; }
    DbSet<Workspace> Workspaces { get; }
    DbSet<WorkspaceMember> WorkspaceMembers { get; }
    DbSet<WorkspaceInvitation> WorkspaceInvitations { get; }
    DbSet<Team> Teams { get; }
    DbSet<TeamMember> TeamMembers { get; }
    DbSet<Service> Services { get; }
    DbSet<ServiceDependency> ServiceDependencies { get; }
    DbSet<Incident> Incidents { get; }
    DbSet<IncidentAffectedService> IncidentAffectedServices { get; }
    DbSet<IncidentResponder> IncidentResponders { get; }
    DbSet<IncidentTask> IncidentTasks { get; }
    DbSet<IncidentMessage> IncidentMessages { get; }
    DbSet<TimelineEvent> TimelineEvents { get; }
    DbSet<Runbook> Runbooks { get; }
    DbSet<RunbookStep> RunbookSteps { get; }
    DbSet<IncidentRunbook> IncidentRunbooks { get; }
    DbSet<IncidentRunbookStep> IncidentRunbookSteps { get; }
    DbSet<EscalationPolicy> EscalationPolicies { get; }
    DbSet<EscalationLevel> EscalationLevels { get; }
    DbSet<EscalationOccurrence> EscalationOccurrences { get; }
    DbSet<NotificationChannel> NotificationChannels { get; }
    DbSet<NotificationDelivery> NotificationDeliveries { get; }
    DbSet<IncidentSubscriber> IncidentSubscribers { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }
    DbSet<IncidentNumberCounter> IncidentNumberCounters { get; }
    DbSet<PostIncidentReview> PostIncidentReviews { get; }
    DbSet<CorrectiveAction> CorrectiveActions { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    Task<IDbContextTransactionScope> BeginTransactionAsync(CancellationToken cancellationToken);
}

public interface IDbContextTransactionScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
    Task RollbackAsync(CancellationToken cancellationToken);
}
