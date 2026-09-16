namespace RealtimeOps.Web.State;

public enum ToastLevel { Info, Success, Warning, Error }

public sealed record ToastMessage(Guid Id, ToastLevel Level, string Text);

public class ToastState
{
    private readonly List<ToastMessage> _messages = new();
    public IReadOnlyList<ToastMessage> Messages => _messages.AsReadOnly();

    public event Action? Changed;

    public void Show(ToastLevel level, string text)
    {
        var message = new ToastMessage(Guid.NewGuid(), level, text);
        _messages.Add(message);
        Changed?.Invoke();
    }

    public void Dismiss(Guid id)
    {
        _messages.RemoveAll(m => m.Id == id);
        Changed?.Invoke();
    }
}
