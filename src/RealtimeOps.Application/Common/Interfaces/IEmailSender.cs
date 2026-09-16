namespace RealtimeOps.Application.Common.Interfaces;

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string bodyText, CancellationToken cancellationToken);
}
