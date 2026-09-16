using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Security;

namespace RealtimeOps.Api.Hubs;

[Authorize]
public class IncidentHub : Hub
{
    private readonly IWorkspaceAccessService _access;
    private readonly IPresenceTracker _presence;
    private readonly ICurrentUserService _currentUser;

    public IncidentHub(IWorkspaceAccessService access, IPresenceTracker presence, ICurrentUserService currentUser)
    {
        _access = access;
        _presence = presence;
        _currentUser = currentUser;
    }

    public override async Task OnConnectedAsync()
    {
        if (_currentUser.UserId.HasValue)
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{_currentUser.UserId.Value}");

        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (_currentUser.UserId.HasValue)
            _presence.Remove(Guid.Empty, _currentUser.UserId.Value);

        return base.OnDisconnectedAsync(exception);
    }

    public async Task JoinWorkspace(Guid workspaceId)
    {
        RequireUser(out var userId);
        await _access.RequireMembershipAsync(workspaceId, userId, Context.ConnectionAborted);
        await Groups.AddToGroupAsync(Context.ConnectionId, $"workspace:{workspaceId}");
        _presence.Touch(workspaceId, userId, null);
        await Clients.Group($"workspace:{workspaceId}").SendAsync(RealtimeEventNames.PresenceChanged,
            new { UserId = userId, IncidentId = (Guid?)null, Online = true }, Context.ConnectionAborted);
    }

    public async Task LeaveWorkspace(Guid workspaceId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"workspace:{workspaceId}");
    }

    public async Task JoinIncident(Guid incidentId)
    {
        RequireUser(out var userId);
        var workspaceId = await _access.RequireIncidentWorkspaceIdAsync(incidentId, userId, Context.ConnectionAborted);
        await Groups.AddToGroupAsync(Context.ConnectionId, $"incident:{incidentId}");
        _presence.Touch(workspaceId, userId, incidentId);
        await Clients.Group($"incident:{incidentId}").SendAsync(RealtimeEventNames.PresenceChanged,
            new { UserId = userId, IncidentId = incidentId, Online = true }, Context.ConnectionAborted);
    }

    public async Task LeaveIncident(Guid incidentId)
    {
        RequireUser(out var userId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"incident:{incidentId}");
        _presence.Remove(Guid.Empty, userId);
        await Clients.Group($"incident:{incidentId}").SendAsync(RealtimeEventNames.PresenceChanged,
            new { UserId = userId, IncidentId = incidentId, Online = false }, Context.ConnectionAborted);
    }

    public async Task SendTyping(Guid incidentId, bool isTyping)
    {
        RequireUser(out var userId);
        await _access.RequireIncidentAccessAsync(incidentId, userId, Context.ConnectionAborted);
        await Clients.OthersInGroup($"incident:{incidentId}").SendAsync(RealtimeEventNames.TypingIndicator,
            new { UserId = userId, IncidentId = incidentId, IsTyping = isTyping }, Context.ConnectionAborted);
    }

    private void RequireUser(out Guid userId)
    {
        if (!_currentUser.UserId.HasValue) throw new HubException("Not authenticated.");
        userId = _currentUser.UserId.Value;
    }
}
