namespace RealtimeOps.Web.State;

public class ThemeState
{
    public bool IsDark { get; private set; }
    public bool SidebarCollapsed { get; private set; }

    public event Action? Changed;

    public void ToggleTheme()
    {
        IsDark = !IsDark;
        Changed?.Invoke();
    }

    public void ToggleSidebar()
    {
        SidebarCollapsed = !SidebarCollapsed;
        Changed?.Invoke();
    }
}
