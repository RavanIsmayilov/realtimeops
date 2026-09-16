using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class IncidentNumberCounter : Entity
{
    public Guid WorkspaceId { get; private set; }
    public int Year { get; private set; }
    public long LastValue { get; private set; }

    private IncidentNumberCounter() { }

    public IncidentNumberCounter(Guid workspaceId, int year)
    {
        WorkspaceId = workspaceId;
        Year = year;
        LastValue = 0;
    }

    public long Increment()
    {
        LastValue++;
        return LastValue;
    }
}
