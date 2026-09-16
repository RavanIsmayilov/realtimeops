using Microsoft.AspNetCore.SignalR;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Api.Hubs;

public class SignalRRealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<IncidentHub> _hubContext;

    public SignalRRealtimeNotifier(IHubContext<IncidentHub> hubContext) => _hubContext = hubContext;

    public Task NotifyWorkspaceAsync(Guid workspaceId, string eventName, object payload, CancellationToken cancellationToken) =>
        _hubContext.Clients.Group($"workspace:{workspaceId}").SendAsync(eventName, payload, cancellationToken);

    public Task NotifyIncidentAsync(Guid incidentId, string eventName, object payload, CancellationToken cancellationToken) =>
        _hubContext.Clients.Group($"incident:{incidentId}").SendAsync(eventName, payload, cancellationToken);

    public Task NotifyUserAsync(Guid userId, string eventName, object payload, CancellationToken cancellationToken) =>
        _hubContext.Clients.Group($"user:{userId}").SendAsync(eventName, payload, cancellationToken);
}
