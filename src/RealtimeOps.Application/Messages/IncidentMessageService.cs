using Microsoft.EntityFrameworkCore;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Application.Common.Models;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Application.Messages;

public class IncidentMessageService : IIncidentMessageService
{
    private static readonly TimeSpan EditWindow = TimeSpan.FromMinutes(15);

    private readonly IApplicationDbContext _db;
    private readonly IWorkspaceAccessService _access;
    private readonly IIncidentEventSequencer _sequencer;
    private readonly IOutboxWriter _outbox;

    public IncidentMessageService(IApplicationDbContext db, IWorkspaceAccessService access, IIncidentEventSequencer sequencer, IOutboxWriter outbox)
    {
        _db = db;
        _access = access;
        _sequencer = sequencer;
        _outbox = outbox;
    }

    public async Task<Result<CursorPageResult<IncidentMessageDto>>> GetForIncidentAsync(Guid incidentId, Guid userId, CursorPageRequest request, CancellationToken cancellationToken)
    {
        await _access.RequireIncidentAccessAsync(incidentId, userId, cancellationToken);

        long beforeSequence = long.MaxValue;
        if (!string.IsNullOrEmpty(request.Cursor) && long.TryParse(request.Cursor, out var parsed)) beforeSequence = parsed;

        var limit = Math.Clamp(request.Limit, 1, 100);

        var messages = await (
            from m in _db.IncidentMessages.AsNoTracking()
            join u in _db.Users.AsNoTracking() on m.AuthorUserId equals u.Id
            where m.IncidentId == incidentId && m.EventSequence < beforeSequence
            orderby m.EventSequence descending
            select new IncidentMessageDto(m.Id, m.IncidentId, m.AuthorUserId, u.DisplayName, m.IsDeleted ? string.Empty : m.Body,
                m.ReplyToMessageId, m.EventSequence, m.IsDeleted, m.CreatedAtUtc, m.EditedAtUtc)
        ).Take(limit + 1).ToListAsync(cancellationToken);

        var hasMore = messages.Count > limit;
        if (hasMore) messages.RemoveAt(messages.Count - 1);
        var nextCursor = messages.Count > 0 ? messages[^1].EventSequence.ToString() : null;

        messages.Reverse();
        return Result.Success(new CursorPageResult<IncidentMessageDto>(messages, hasMore ? nextCursor : null, hasMore));
    }

    public async Task<Result<IncidentMessageDto>> CreateAsync(Guid incidentId, Guid actorUserId, CreateMessageRequest request, CancellationToken cancellationToken)
    {
        var incident = await _db.Incidents.AsNoTracking().FirstOrDefaultAsync(i => i.Id == incidentId, cancellationToken);
        if (incident is null) return Result.Failure<IncidentMessageDto>(Error.NotFound("Incident not found."));

        await _access.RequirePermissionAsync(incident.WorkspaceId, actorUserId, Permission.ParticipateInIncident, cancellationToken);

        if (request.ReplyToMessageId.HasValue)
        {
            var replyExists = await _db.IncidentMessages.AnyAsync(m => m.Id == request.ReplyToMessageId.Value && m.IncidentId == incidentId, cancellationToken);
            if (!replyExists) return Result.Failure<IncidentMessageDto>(Error.Validation("The message being replied to does not exist in this incident."));
        }

        var sequence = await _sequencer.AllocateNextAsync(incidentId, cancellationToken);
        var message = new IncidentMessage(incidentId, incident.WorkspaceId, actorUserId, request.Body, request.ReplyToMessageId, sequence);
        _db.IncidentMessages.Add(message);

        var author = await _db.Users.AsNoTracking().FirstAsync(u => u.Id == actorUserId, cancellationToken);
        var dto = ToDto(message, author.DisplayName);

        _outbox.Enqueue(incident.WorkspaceId, OutboxMessageTypes.RealtimeEvent, new
        {
            Group = $"incident:{incidentId}",
            EventName = RealtimeEventNames.MessageCreated,
            Payload = dto
        });
        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(dto);
    }

    public async Task<Result<IncidentMessageDto>> EditAsync(Guid messageId, Guid actorUserId, EditMessageRequest request, CancellationToken cancellationToken)
    {
        var message = await _db.IncidentMessages.FirstOrDefaultAsync(m => m.Id == messageId, cancellationToken);
        if (message is null) return Result.Failure<IncidentMessageDto>(Error.NotFound("Message not found."));

        var access = await _access.RequireMembershipAsync(message.WorkspaceId, actorUserId, cancellationToken);
        var isModerator = RolePermissions.Has(access.Role, Permission.ModerateMessages);

        if (!message.CanEdit(actorUserId, isModerator, EditWindow))
            return Result.Failure<IncidentMessageDto>(Error.Forbidden("This message can no longer be edited."));

        message.Edit(request.Body);

        var author = await _db.Users.AsNoTracking().FirstAsync(u => u.Id == message.AuthorUserId, cancellationToken);
        var dto = ToDto(message, author.DisplayName);

        _outbox.Enqueue(message.WorkspaceId, OutboxMessageTypes.RealtimeEvent, new
        {
            Group = $"incident:{message.IncidentId}",
            EventName = RealtimeEventNames.MessageUpdated,
            Payload = dto
        });
        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success(dto);
    }

    public async Task<Result> DeleteAsync(Guid messageId, Guid actorUserId, CancellationToken cancellationToken)
    {
        var message = await _db.IncidentMessages.FirstOrDefaultAsync(m => m.Id == messageId, cancellationToken);
        if (message is null) return Result.Failure(Error.NotFound("Message not found."));

        var access = await _access.RequireMembershipAsync(message.WorkspaceId, actorUserId, cancellationToken);
        var isModerator = RolePermissions.Has(access.Role, Permission.ModerateMessages);

        if (!message.CanEdit(actorUserId, isModerator, EditWindow) && !isModerator)
            return Result.Failure(Error.Forbidden("This message can no longer be deleted."));

        message.SoftDelete();

        _outbox.Enqueue(message.WorkspaceId, OutboxMessageTypes.RealtimeEvent, new
        {
            Group = $"incident:{message.IncidentId}",
            EventName = RealtimeEventNames.MessageUpdated,
            Payload = new { message.Id, message.IncidentId, IsDeleted = true }
        });
        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static IncidentMessageDto ToDto(IncidentMessage m, string authorName) => new(m.Id, m.IncidentId, m.AuthorUserId,
        authorName, m.IsDeleted ? string.Empty : m.Body, m.ReplyToMessageId, m.EventSequence, m.IsDeleted, m.CreatedAtUtc, m.EditedAtUtc);
}
