using FluentValidation;

namespace RealtimeOps.Application.Escalations;

public class CreateEscalationLevelRequestValidator : AbstractValidator<CreateEscalationLevelRequest>
{
    public CreateEscalationLevelRequestValidator()
    {
        RuleFor(x => x.Order).GreaterThan(0);
        RuleFor(x => x.DelayMinutes).GreaterThanOrEqualTo(0);
        RuleFor(x => x.RepeatPolicy).IsInEnum();
    }
}

public class CreateEscalationPolicyRequestValidator : AbstractValidator<CreateEscalationPolicyRequest>
{
    public CreateEscalationPolicyRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Levels).NotEmpty();
        RuleForEach(x => x.Levels).SetValidator(new CreateEscalationLevelRequestValidator());
    }
}

public class UpdateEscalationPolicyRequestValidator : AbstractValidator<UpdateEscalationPolicyRequest>
{
    public UpdateEscalationPolicyRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Levels).NotEmpty();
        RuleForEach(x => x.Levels).SetValidator(new CreateEscalationLevelRequestValidator());
    }
}
