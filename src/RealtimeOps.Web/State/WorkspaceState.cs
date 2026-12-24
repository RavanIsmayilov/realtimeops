using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using RealtimeOps.Application.Workspaces;
using RealtimeOps.Infrastructure.Identity;

namespace RealtimeOps.Web.State;

public class WorkspaceState(IServiceScopeFactory scopes, AuthenticationStateProvider authentication)
{
    private Task<ApplicationUser?>? _user;

    public WorkspaceDto? Current { get; private set; }
    public IReadOnlyList<WorkspaceDto> Available { get; private set; } = Array.Empty<WorkspaceDto>();

    public event Action? Changed;

    /// <summary>
    /// Loads the signed-in user and the workspaces once. The layout and the page start at the same time and share
    /// one DbContext, which allows one query at a time, so this uses its own.
    /// </summary>
    public Task<ApplicationUser?> LoadAsync() => _user ??= LoadUserAsync();

    private async Task<ApplicationUser?> LoadUserAsync()
    {
        var name = (await authentication.GetAuthenticationStateAsync()).User.Identity?.Name;
        if (string.IsNullOrEmpty(name)) return null;

        await using var scope = scopes.CreateAsyncScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>().FindByNameAsync(name);
        if (user is null) return null;

        var workspaces = await scope.ServiceProvider.GetRequiredService<IWorkspaceService>()
            .GetForUserAsync(user.Id, CancellationToken.None);
        if (workspaces.IsSuccess) SetAvailable(workspaces.Value);
        return user;
    }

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
