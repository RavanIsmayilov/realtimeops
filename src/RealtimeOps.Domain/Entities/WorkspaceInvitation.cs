using RealtimeOps.Domain.Common;
using RealtimeOps.Domain.Enums;

namespace RealtimeOps.Domain.Entities;

public class WorkspaceInvitation : Entity, IAuditableEntity
{
    public Guid WorkspaceId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public WorkspaceRole Role { get; private set; }
    public string Token { get; private set; } = string.Empty;
    public Guid InvitedByUserId { get; private set; }
    public WorkspaceInvitationStatus Status { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    private WorkspaceInvitation() { }

    public WorkspaceInvitation(Guid workspaceId, string email, WorkspaceRole role, Guid invitedByUserId, string token, TimeSpan validity)
    {
        WorkspaceId = workspaceId;
        Email = email;
        Role = role;
        InvitedByUserId = invitedByUserId;
        Token = token;
        Status = WorkspaceInvitationStatus.Pending;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
        ExpiresAtUtc = CreatedAtUtc.Add(validity);
    }

    public bool IsExpired => Status == WorkspaceInvitationStatus.Pending && DateTimeOffset.UtcNow > ExpiresAtUtc;

    public void Accept()
    {
        if (Status != WorkspaceInvitationStatus.Pending || IsExpired)
            throw new InvalidOperationException("Invitation cannot be accepted.");
        Status = WorkspaceInvitationStatus.Accepted;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Revoke()
    {
        Status = WorkspaceInvitationStatus.Revoked;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void MarkExpired()
    {
        Status = WorkspaceInvitationStatus.Expired;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}
