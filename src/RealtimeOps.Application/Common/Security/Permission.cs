using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Application.Common.Security;

public enum Permission
{
    ManageWorkspace,
    ManageMembers,
    ManageTeams,
    ManageServices,
    ManageRunbooks,
    ManageEscalationPolicies,
    ManageNotificationChannels,
    CreateIncident,
    ManageIncidentLifecycle,
    ChangeIncidentSeverity,
    ParticipateInIncident,
    ModerateMessages,
    ViewWorkspace
}

public static class RolePermissions
{
    private static readonly Dictionary<WorkspaceRole, HashSet<Permission>> Map = new()
    {
        [WorkspaceRole.Owner] = new HashSet<Permission>(Enum.GetValues<Permission>()),
        [WorkspaceRole.Administrator] = new HashSet<Permission>
        {
            Permission.ManageMembers, Permission.ManageTeams, Permission.ManageServices,
            Permission.ManageRunbooks, Permission.ManageEscalationPolicies, Permission.ManageNotificationChannels,
            Permission.CreateIncident, Permission.ManageIncidentLifecycle, Permission.ChangeIncidentSeverity,
            Permission.ParticipateInIncident, Permission.ModerateMessages, Permission.ViewWorkspace
        },
        [WorkspaceRole.IncidentCommander] = new HashSet<Permission>
        {
            Permission.CreateIncident, Permission.ManageIncidentLifecycle, Permission.ChangeIncidentSeverity,
            Permission.ParticipateInIncident, Permission.ViewWorkspace
        },
        [WorkspaceRole.Responder] = new HashSet<Permission>
        {
            Permission.ParticipateInIncident, Permission.ViewWorkspace
        },
        [WorkspaceRole.Observer] = new HashSet<Permission>
        {
            Permission.ViewWorkspace
        }
    };

    public static bool Has(WorkspaceRole role, Permission permission) =>
        Map.TryGetValue(role, out var permissions) && permissions.Contains(permission);
}
