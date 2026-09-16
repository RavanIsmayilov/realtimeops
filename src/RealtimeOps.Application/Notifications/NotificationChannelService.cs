using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Application.Notifications;

public class NotificationChannelService : INotificationChannelService
{
    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly ISecretProtector _secretProtector;
    private readonly IAuditWriter _audit;

    public NotificationChannelService(IApplicationDbContext db, IWorkspaceAccessService access, ISecretProtector secretProtector, IAuditWriter audit)
    {
        _db = db;
        _access = access;
        _secretProtector = secretProtector;
        _audit = audit;
    }

    public async Task<Result<IReadOnlyList<NotificationChannelDto>>> GetAllAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken)
    {
        await _access.RequireMembershipAsync(workspaceId, userId, cancellationToken);
        var channels = await _db.NotificationChannels.AsNoTracking().Where(c => c.WorkspaceId == workspaceId).ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<NotificationChannelDto>>(channels.Select(ToDto).ToList());
    }

    public async Task<Result<NotificationChannelDto>> CreateAsync(Guid workspaceId, Guid actorUserId, CreateNotificationChannelRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageNotificationChannels, cancellationToken);

        var encryptedSecret = string.IsNullOrWhiteSpace(request.Secret) ? null : _secretProtector.Protect(request.Secret);
        var channel = new NotificationChannel(workspaceId, request.Name, request.Type, request.WebhookUrl, encryptedSecret);

        _db.NotificationChannels.Add(channel);
        _audit.Record(workspaceId, "NotificationChannelCreated", nameof(NotificationChannel), channel.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(channel));
    }

    public async Task<Result<NotificationChannelDto>> UpdateAsync(Guid workspaceId, Guid channelId, Guid actorUserId, UpdateNotificationChannelRequest request, CancellationToken cancellationToken)
    {
        await _access.RequirePermissionAsync(workspaceId, actorUserId, Permission.ManageNotificationChannels, cancellationToken);

        var channel = await _db.NotificationChannels.FirstOrDefaultAsync(c => c.Id == channelId && c.WorkspaceId == workspaceId, cancellationToken);
        if (channel is null) return Result.Failure<NotificationChannelDto>(Error.NotFound("Notification channel not found."));

        var encryptedSecret = string.IsNullOrWhiteSpace(request.Secret) ? null : _secretProtector.Protect(request.Secret);
        channel.Update(request.Name, request.WebhookUrl, encryptedSecret, request.IsActive);

        _audit.Record(workspaceId, "NotificationChannelUpdated", nameof(NotificationChannel), channel.Id);
        await _db.SaveChangesAsync(cancellationToken);
        return Result.Success(ToDto(channel));
    }

    private NotificationChannelDto ToDto(NotificationChannel c) => new(c.Id, c.Name, c.Type, c.WebhookUrl,
        c.EncryptedSecret is null ? null : _secretProtector.Mask(_secretProtector.Unprotect(c.EncryptedSecret)), c.IsActive);
}
