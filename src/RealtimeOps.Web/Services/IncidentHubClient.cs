using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Options;
using RealtimeOps.Infrastructure.Identity;
using RealtimeOps.Infrastructure.Security;

namespace RealtimeOps.Web.Services;

public class HubConnectionOptions
{
    public string ApiBaseUrl { get; set; } = "https://localhost:5443";
}

public class IncidentHubClient : IAsyncDisposable
{
    private readonly HubConnectionOptions _options;
    private readonly JwtTokenService _tokenService;
    private HubConnection? _connection;

    public event Func<string, object, Task>? EventReceived;
    public event Func<Task>? Reconnected;
    public event Func<Task>? ConnectionLost;

    public HubConnectionState State => _connection?.State ?? HubConnectionState.Disconnected;

    public IncidentHubClient(IOptions<HubConnectionOptions> options, JwtTokenService tokenService)
    {
        _options = options.Value;
        _tokenService = tokenService;
    }

    public async Task ConnectAsync(ApplicationUser user)
    {
        if (_connection is not null) return;

        var token = _tokenService.CreateToken(user);

        _connection = new HubConnectionBuilder()
            .WithUrl($"{_options.ApiBaseUrl}/hubs/incidents", options => { options.AccessTokenProvider = () => Task.FromResult<string?>(token); })
            .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30) })
            .Build();

        foreach (var eventName in KnownEvents)
        {
            _connection.On<object>(eventName, payload => EventReceived?.Invoke(eventName, payload) ?? Task.CompletedTask);
        }

        _connection.Reconnected += _ => Reconnected?.Invoke() ?? Task.CompletedTask;
        _connection.Closed += _ => ConnectionLost?.Invoke() ?? Task.CompletedTask;

        await _connection.StartAsync();
    }

    public Task JoinWorkspaceAsync(Guid workspaceId) => InvokeAsync("JoinWorkspace", workspaceId);
    public Task JoinIncidentAsync(Guid incidentId) => InvokeAsync("JoinIncident", incidentId);
    public Task LeaveIncidentAsync(Guid incidentId) => InvokeAsync("LeaveIncident", incidentId);
    public Task SendTypingAsync(Guid incidentId, bool isTyping) => InvokeAsync("SendTyping", incidentId, isTyping);

    private Task InvokeAsync(string method, params object[] args) =>
        _connection is { State: HubConnectionState.Connected } ? _connection.InvokeCoreAsync(method, args) : Task.CompletedTask;

    private static readonly string[] KnownEvents =
    {
        "IncidentCreated", "IncidentUpdated", "IncidentStatusChanged", "IncidentSeverityChanged",
        "ResponderJoined", "ResponderLeft", "ResponderAssignmentChanged", "TaskCreated", "TaskUpdated",
        "TaskCompleted", "MessageCreated", "MessageUpdated", "TimelineEventCreated", "RunbookProgressChanged",
        "EscalationTriggered", "NotificationDeliveryUpdated", "PresenceChanged", "TypingIndicator"
    };

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null) await _connection.DisposeAsync();
    }
}
