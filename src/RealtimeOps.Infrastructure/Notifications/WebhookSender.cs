using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Infrastructure.Notifications;

public sealed record WebhookSendResult(bool Success, int? StatusCode, string? Error);

public interface IWebhookSender
{
    Task<WebhookSendResult> SendAsync(string url, string secret, string payloadJson, string idempotencyKey, string eventId, CancellationToken cancellationToken);
}

public class WebhookOptions
{
    public int TimeoutSeconds { get; set; } = 10;
    public int MaxRedirects { get; set; } = 3;
    public int MaxResponseBytes { get; set; } = 65536;
}

public class WebhookSender : IWebhookSender
{
    private readonly IWebhookUrlValidator _validator;
    private readonly WebhookOptions _options;

    public WebhookSender(IWebhookUrlValidator validator, Microsoft.Extensions.Options.IOptions<WebhookOptions> options)
    {
        _validator = validator;
        _options = options.Value;
    }

    public async Task<WebhookSendResult> SendAsync(string url, string secret, string payloadJson, string idempotencyKey, string eventId, CancellationToken cancellationToken)
    {
        var currentUrl = url;

        for (var hop = 0; hop <= _options.MaxRedirects; hop++)
        {
            var destination = await _validator.ValidateAsync(currentUrl, cancellationToken);

            using var handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                ConnectCallback = async (context, ct) =>
                {
                    var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
                    try
                    {
                        await socket.ConnectAsync(new IPEndPoint(destination.ResolvedAddress, context.DnsEndPoint.Port), ct);
                        return new NetworkStream(socket, ownsSocket: true);
                    }
                    catch
                    {
                        socket.Dispose();
                        throw;
                    }
                }
            };

            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds) };

            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            var signature = ComputeSignature(secret, timestamp, payloadJson);

            using var request = new HttpRequestMessage(HttpMethod.Post, destination.Uri);
            request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");
            request.Headers.Add("X-RealtimeOps-Signature", signature);
            request.Headers.Add("X-RealtimeOps-Timestamp", timestamp);
            request.Headers.Add("X-RealtimeOps-Event-Id", eventId);
            request.Headers.Add("X-RealtimeOps-Idempotency-Key", idempotencyKey);

            try
            {
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

                if (response.StatusCode is HttpStatusCode.MovedPermanently or HttpStatusCode.Redirect or HttpStatusCode.Found
                    or HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect)
                {
                    var location = response.Headers.Location;
                    if (location is null) return new WebhookSendResult(false, (int)response.StatusCode, "Redirect without a location header.");
                    currentUrl = location.IsAbsoluteUri ? location.ToString() : new Uri(destination.Uri, location).ToString();
                    continue;
                }

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                var buffer = new byte[_options.MaxResponseBytes];
                await stream.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken);

                return response.IsSuccessStatusCode
                    ? new WebhookSendResult(true, (int)response.StatusCode, null)
                    : new WebhookSendResult(false, (int)response.StatusCode, $"Webhook responded with status {(int)response.StatusCode}.");
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or SocketException)
            {
                return new WebhookSendResult(false, null, ex.Message);
            }
        }

        return new WebhookSendResult(false, null, "Too many redirects.");
    }

    private static string ComputeSignature(string secret, string timestamp, string payloadJson)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes($"{timestamp}.{payloadJson}"));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
