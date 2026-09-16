namespace RealtimeOps.Application.Common.Interfaces;

public interface IIncidentNumberGenerator
{
    Task<string> NextAsync(Guid workspaceId, int year, CancellationToken cancellationToken);
}
