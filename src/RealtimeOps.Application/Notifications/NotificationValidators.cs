using FluentValidation;
using RealtimeOps.Domain.Enums;
using RealtimeOps.Domain.ValueObjects;

namespace RealtimeOps.Application.Notifications;

public class CreateNotificationChannelRequestValidator : AbstractValidator<CreateNotificationChannelRequest>
{
    public CreateNotificationChannelRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Type).IsInEnum();
        When(x => x.Type == NotificationChannelType.Webhook, () =>
        {
            RuleFor(x => x.WebhookUrl).NotEmpty().Must(u => HttpUrl.TryCreate(u, out _, out _))
                .WithMessage("A valid http(s) webhook URL is required.");
        });
    }
}

public class UpdateNotificationChannelRequestValidator : AbstractValidator<UpdateNotificationChannelRequest>
{
    public UpdateNotificationChannelRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.WebhookUrl).Must(u => string.IsNullOrWhiteSpace(u) || HttpUrl.TryCreate(u, out _, out _))
            .WithMessage("Webhook URL must be a valid http(s) URL.");
    }
}
