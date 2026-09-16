using RealtimeOps.Application.Workspaces;

namespace RealtimeOps.Web.State;

public class WorkspaceState
{
    public WorkspaceDto? Current { get; private set; }
    public IReadOnlyList<WorkspaceDto> Available { get; private set; } = Array.Empty<WorkspaceDto>();

    public event Action? Changed;

    public void SetAvailable(IReadOnlyList<WorkspaceDto> workspaces)
    {
        Available = workspaces;
        if (Current is null || Available.All(w => w.Id != Current.Id))
            Current = workspaces.FirstOrDefault();
        Changed?.Invoke();
    }

    public void SetCurrent(Guid workspaceId)
    {
        var match = Available.FirstOrDefault(w => w.Id == workspaceId);
        if (match is null) return;
        Current = match;
        Changed?.Invoke();
    }
}
