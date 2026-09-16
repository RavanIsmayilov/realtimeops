using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class TeamMember : Entity
{
    public Guid TeamId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private TeamMember() { }

    public TeamMember(Guid teamId, Guid userId)
    {
        TeamId = teamId;
        UserId = userId;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }
}
