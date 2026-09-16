using System.Net;

namespace RealtimeOps.Application.Common.Interfaces;

public sealed record ValidatedWebhookDestination(Uri Uri, IPAddress ResolvedAddress);

public interface IWebhookUrlValidator
{
    Task<ValidatedWebhookDestination> ValidateAsync(string url, CancellationToken cancellationToken);
}
