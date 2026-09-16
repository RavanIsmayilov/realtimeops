using Microsoft.Extensions.Options;
using RealtimeOps.Application.Common.Interfaces;

namespace RealtimeOps.Infrastructure.Notifications;

public class EmailOptions
{
    public string DevOutputDirectory { get; set; } = "devmail";
}

public class DevFileEmailSender : IEmailSender
{
    private readonly EmailOptions _options;

    public DevFileEmailSender(IOptions<EmailOptions> options) => _options = options.Value;

    public async Task SendAsync(string toEmail, string subject, string bodyText, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_options.DevOutputDirectory);

        var safeAddress = string.Join("_", toEmail.Split(Path.GetInvalidFileNameChars()));
        var fileName = $"{DateTimeOffset.UtcNow:yyyyMMddTHHmmssfff}_{safeAddress}.txt";
        var path = Path.Combine(_options.DevOutputDirectory, fileName);

        var content = $"To: {toEmail}\nSubject: {subject}\nSent (UTC): {DateTimeOffset.UtcNow:O}\n\n{bodyText}\n";
        await File.WriteAllTextAsync(path, content, cancellationToken);
    }
}
