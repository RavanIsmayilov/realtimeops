using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using RealtimeOps.Application.Audit;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Application.Dashboard;
using RealtimeOps.Application.Escalations;
using RealtimeOps.Application.Identity;
using RealtimeOps.Application.Incidents;
using RealtimeOps.Application.Messages;
using RealtimeOps.Application.Notifications;
using RealtimeOps.Application.Reviews;
using RealtimeOps.Application.Runbooks;
using RealtimeOps.Application.Services;
using RealtimeOps.Application.Tasks;
using RealtimeOps.Application.Teams;
using RealtimeOps.Application.Timeline;
using RealtimeOps.Application.Workspaces;

namespace RealtimeOps.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining(typeof(DependencyInjection));

        services.AddScoped<IWorkspaceAccessService, WorkspaceAccessService>();
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<ITeamService, TeamService>();
        services.AddScoped<IServiceCatalogService, ServiceCatalogService>();
        services.AddScoped<IIncidentService, IncidentService>();
        services.AddScoped<IIncidentTaskService, IncidentTaskService>();
        services.AddScoped<IIncidentMessageService, IncidentMessageService>();
        services.AddScoped<ITimelineWriter, TimelineWriter>();
        services.AddScoped<ITimelineQueryService, TimelineQueryService>();
        services.AddScoped<IRunbookService, RunbookService>();
        services.AddScoped<IIncidentRunbookService, IncidentRunbookService>();
        services.AddScoped<IEscalationScheduler, EscalationScheduler>();
        services.AddScoped<IEscalationExecutor, EscalationExecutor>();
        services.AddScoped<IEscalationPolicyService, EscalationPolicyService>();
        services.AddScoped<INotificationChannelService, NotificationChannelService>();
        services.AddScoped<INotificationQueryService, NotificationQueryService>();
        services.AddScoped<IPostIncidentReviewService, PostIncidentReviewService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAuditQueryService, AuditQueryService>();
        services.AddScoped<IUserProfileService, UserProfileService>();

        return services;
    }
}
