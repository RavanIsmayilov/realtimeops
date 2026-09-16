using FluentValidation;

namespace RealtimeOps.Application.Tasks;

public class CreateIncidentTaskRequestValidator : AbstractValidator<CreateIncidentTaskRequest>
{
    public CreateIncidentTaskRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Priority).IsInEnum();
    }
}

public class UpdateIncidentTaskRequestValidator : AbstractValidator<UpdateIncidentTaskRequest>
{
    public UpdateIncidentTaskRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Priority).IsInEnum();
    }
}

public class ChangeTaskStatusRequestValidator : AbstractValidator<ChangeTaskStatusRequest>
{
    public ChangeTaskStatusRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Reason).MaximumLength(1000);
    }
}
