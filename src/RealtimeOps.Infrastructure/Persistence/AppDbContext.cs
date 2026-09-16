using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Infrastructure.Identity;

namespace RealtimeOps.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IApplicationDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> DomainUsers => Set<User>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<WorkspaceInvitation> WorkspaceInvitations => Set<WorkspaceInvitation>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ServiceDependency> ServiceDependencies => Set<ServiceDependency>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentAffectedService> IncidentAffectedServices => Set<IncidentAffectedService>();
    public DbSet<IncidentResponder> IncidentResponders => Set<IncidentResponder>();
    public DbSet<IncidentTask> IncidentTasks => Set<IncidentTask>();
    public DbSet<IncidentMessage> IncidentMessages => Set<IncidentMessage>();
    public DbSet<TimelineEvent> TimelineEvents => Set<TimelineEvent>();
    public DbSet<Runbook> Runbooks => Set<Runbook>();
    public DbSet<RunbookStep> RunbookSteps => Set<RunbookStep>();
    public DbSet<IncidentRunbook> IncidentRunbooks => Set<IncidentRunbook>();
    public DbSet<IncidentRunbookStep> IncidentRunbookSteps => Set<IncidentRunbookStep>();
    public DbSet<EscalationPolicy> EscalationPolicies => Set<EscalationPolicy>();
    public DbSet<EscalationLevel> EscalationLevels => Set<EscalationLevel>();
    public DbSet<EscalationOccurrence> EscalationOccurrences => Set<EscalationOccurrence>();
    public DbSet<NotificationChannel> NotificationChannels => Set<NotificationChannel>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<IncidentSubscriber> IncidentSubscribers => Set<IncidentSubscriber>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<IncidentNumberCounter> IncidentNumberCounters => Set<IncidentNumberCounter>();
    public DbSet<PostIncidentReview> PostIncidentReviews => Set<PostIncidentReview>();
    public DbSet<CorrectiveAction> CorrectiveActions => Set<CorrectiveAction>();

    DbSet<User> IApplicationDbContext.Users => DomainUsers;
    DbSet<Workspace> IApplicationDbContext.Workspaces => Workspaces;
    DbSet<WorkspaceMember> IApplicationDbContext.WorkspaceMembers => WorkspaceMembers;
    DbSet<WorkspaceInvitation> IApplicationDbContext.WorkspaceInvitations => WorkspaceInvitations;
    DbSet<Team> IApplicationDbContext.Teams => Teams;
    DbSet<TeamMember> IApplicationDbContext.TeamMembers => TeamMembers;
    DbSet<Service> IApplicationDbContext.Services => Services;
    DbSet<ServiceDependency> IApplicationDbContext.ServiceDependencies => ServiceDependencies;
    DbSet<Incident> IApplicationDbContext.Incidents => Incidents;
    DbSet<IncidentAffectedService> IApplicationDbContext.IncidentAffectedServices => IncidentAffectedServices;
    DbSet<IncidentResponder> IApplicationDbContext.IncidentResponders => IncidentResponders;
    DbSet<IncidentTask> IApplicationDbContext.IncidentTasks => IncidentTasks;
    DbSet<IncidentMessage> IApplicationDbContext.IncidentMessages => IncidentMessages;
    DbSet<TimelineEvent> IApplicationDbContext.TimelineEvents => TimelineEvents;
    DbSet<Runbook> IApplicationDbContext.Runbooks => Runbooks;
    DbSet<RunbookStep> IApplicationDbContext.RunbookSteps => RunbookSteps;
    DbSet<IncidentRunbook> IApplicationDbContext.IncidentRunbooks => IncidentRunbooks;
    DbSet<IncidentRunbookStep> IApplicationDbContext.IncidentRunbookSteps => IncidentRunbookSteps;
    DbSet<EscalationPolicy> IApplicationDbContext.EscalationPolicies => EscalationPolicies;
    DbSet<EscalationLevel> IApplicationDbContext.EscalationLevels => EscalationLevels;
    DbSet<EscalationOccurrence> IApplicationDbContext.EscalationOccurrences => EscalationOccurrences;
    DbSet<NotificationChannel> IApplicationDbContext.NotificationChannels => NotificationChannels;
    DbSet<NotificationDelivery> IApplicationDbContext.NotificationDeliveries => NotificationDeliveries;
    DbSet<IncidentSubscriber> IApplicationDbContext.IncidentSubscribers => IncidentSubscribers;
    DbSet<AuditLog> IApplicationDbContext.AuditLogs => AuditLogs;
    DbSet<OutboxMessage> IApplicationDbContext.OutboxMessages => OutboxMessages;
    DbSet<IncidentNumberCounter> IApplicationDbContext.IncidentNumberCounters => IncidentNumberCounters;
    DbSet<PostIncidentReview> IApplicationDbContext.PostIncidentReviews => PostIncidentReviews;
    DbSet<CorrectiveAction> IApplicationDbContext.CorrectiveActions => CorrectiveActions;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public async Task<IDbContextTransactionScope> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        return new DbContextTransactionScope(transaction);
    }

    private sealed class DbContextTransactionScope : IDbContextTransactionScope
    {
        private readonly IDbContextTransaction _transaction;
        public DbContextTransactionScope(IDbContextTransaction transaction) => _transaction = transaction;
        public Task CommitAsync(CancellationToken cancellationToken) => _transaction.CommitAsync(cancellationToken);
        public Task RollbackAsync(CancellationToken cancellationToken) => _transaction.RollbackAsync(cancellationToken);
        public ValueTask DisposeAsync() => _transaction.DisposeAsync();
    }
}
