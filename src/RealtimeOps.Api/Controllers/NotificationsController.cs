using Microsoft.AspNetCore.Mvc;
using RealtimeOps.Application.Notifications;

namespace RealtimeOps.Api.Controllers;

[Route("api/v1/workspaces/{workspaceId:guid}/notification-channels")]
public class NotificationChannelsController : ApiControllerBase
{
    private readonly INotificationChannelService _channelService;

    public NotificationChannelsController(INotificationChannelService channelService) => _channelService = channelService;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<NotificationChannelDto>>> GetAll(Guid workspaceId, CancellationToken cancellationToken) =>
        FromResult(await _channelService.GetAllAsync(workspaceId, CurrentUserId, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<NotificationChannelDto>> Create(Guid workspaceId, CreateNotificationChannelRequest request, CancellationToken cancellationToken) =>
        FromResult(await _channelService.CreateAsync(workspaceId, CurrentUserId, request, cancellationToken));

    [HttpPut("{channelId:guid}")]
    public async Task<ActionResult<NotificationChannelDto>> Update(Guid workspaceId, Guid channelId, UpdateNotificationChannelRequest request, CancellationToken cancellationToken) =>
        FromResult(await _channelService.UpdateAsync(workspaceId, channelId, CurrentUserId, request, cancellationToken));
}

public class NotificationsController : ApiControllerBase
{
    private readonly INotificationQueryService _notificationQueryService;

    public NotificationsController(INotificationQueryService notificationQueryService) => _notificationQueryService = notificationQueryService;

    [HttpGet("~/api/v1/workspaces/{workspaceId:guid}/notifications")]
    public async Task<ActionResult<IReadOnlyList<NotificationDeliveryDto>>> GetForUser(Guid workspaceId, CancellationToken cancellationToken) =>
        FromResult(await _notificationQueryService.GetForUserAsync(workspaceId, CurrentUserId, cancellationToken));

    [HttpGet("~/api/v1/incidents/{incidentId:guid}/notifications")]
    public async Task<ActionResult<IReadOnlyList<NotificationDeliveryDto>>> GetForIncident(Guid incidentId, CancellationToken cancellationToken) =>
        FromResult(await _notificationQueryService.GetForIncidentAsync(incidentId, CurrentUserId, cancellationToken));
}
