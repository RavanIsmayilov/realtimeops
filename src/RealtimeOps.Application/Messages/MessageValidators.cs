using FluentValidation;
using RealtimeOps.Domain.Entities;

namespace RealtimeOps.Application.Messages;

public class CreateMessageRequestValidator : AbstractValidator<CreateMessageRequest>
{
    public CreateMessageRequestValidator()
    {
        RuleFor(x => x.Body).NotEmpty().MaximumLength(IncidentMessage.MaxBodyLength);
        RuleFor(x => x.Body).Must(b => !b.Contains('<') && !b.Contains('>')).WithMessage("HTML is not allowed in messages.");
    }
}

public class EditMessageRequestValidator : AbstractValidator<EditMessageRequest>
{
    public EditMessageRequestValidator()
    {
        RuleFor(x => x.Body).NotEmpty().MaximumLength(IncidentMessage.MaxBodyLength);
        RuleFor(x => x.Body).Must(b => !b.Contains('<') && !b.Contains('>')).WithMessage("HTML is not allowed in messages.");
    }
}
