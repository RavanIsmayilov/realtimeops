using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using RealtimeOps.Application.Common.Security;
using RealtimeOps.Infrastructure.Identity;
using RealtimeOps.Web.State;

namespace RealtimeOps.Web.Components;

public abstract class WorkspacePageBase : ComponentBase
{
    [Inject] protected AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
    [Inject] protected UserManager<ApplicationUser> UserManager { get; set; } = default!;
    [Inject] protected WorkspaceState WorkspaceState { get; set; } = default!;
    [Inject] protected ToastState Toasts { get; set; } = default!;

    protected Guid CurrentUserId { get; private set; }
    protected Guid WorkspaceId => WorkspaceState.Current?.Id ?? Guid.Empty;
    protected bool IsInitializing { get; private set; } = true;

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
        var name = authState.User.Identity?.Name;
        if (!string.IsNullOrEmpty(name))
        {
            var user = await UserManager.FindByNameAsync(name);
            if (user is not null) CurrentUserId = user.Id;
        }

        try
        {
            await OnWorkspaceReadyAsync();
        }
        catch (WorkspaceAccessDeniedException ex)
        {
            Toasts.Show(ToastLevel.Error, ex.Message);
        }

        IsInitializing = false;
    }

    protected virtual Task OnWorkspaceReadyAsync() => Task.CompletedTask;
}
