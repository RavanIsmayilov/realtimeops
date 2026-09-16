using System.Net;
using System.Net.Sockets;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Infrastructure.Notifications;

public class WebhookUrlValidator : IWebhookUrlValidator
{
    public async Task<ValidatedWebhookDestination> ValidateAsync(string url, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            throw new InvalidOperationException("Webhook URL is not well formed.");

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Only http and https webhook URLs are allowed.");

        if (!string.IsNullOrEmpty(uri.UserInfo))
            throw new InvalidOperationException("Webhook URLs with embedded credentials are not allowed.");

        var addresses = await Dns.GetHostAddressesAsync(uri.Host, cancellationToken);
        if (addresses.Length == 0)
            throw new InvalidOperationException("Webhook host could not be resolved.");

        var resolved = addresses.FirstOrDefault(IsAllowedAddress)
            ?? throw new InvalidOperationException("Webhook destination resolves to a disallowed network address.");

        return new ValidatedWebhookDestination(uri, resolved);
    }

    public static bool IsAllowedAddress(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)) return false;
        if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal || address.IsIPv6Multicast) return false;

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var bytes = address.GetAddressBytes();

            if (bytes[0] == 10) return false;
            if (bytes[0] == 172 && bytes[1] is >= 16 and <= 31) return false;
            if (bytes[0] == 192 && bytes[1] == 168) return false;
            if (bytes[0] == 169 && bytes[1] == 254) return false;
            if (bytes[0] == 127) return false;
            if (bytes[0] >= 224) return false;
            if (bytes[0] == 100 && bytes[1] is >= 64 and <= 127) return false;
        }

        if (address.IsIPv4MappedToIPv6 && !IsAllowedAddress(address.MapToIPv4())) return false;

        return true;
    }
}
