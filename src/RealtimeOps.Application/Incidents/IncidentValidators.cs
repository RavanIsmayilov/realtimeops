using FluentValidation;

namespace RealtimeOps.Application.Incidents;

public class CreateIncidentRequestValidator : AbstractValidator<CreateIncidentRequest>
{
    public CreateIncidentRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Severity).IsInEnum();
        RuleFor(x => x.DetectionSource).MaximumLength(200);
    }
}

public class UpdateIncidentDetailsRequestValidator : AbstractValidator<UpdateIncidentDetailsRequest>
{
    public UpdateIncidentDetailsRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.CustomerImpactSummary).MaximumLength(4000);
        RuleFor(x => x.InternalSummary).MaximumLength(4000);
    }
}

public class ChangeIncidentStatusRequestValidator : AbstractValidator<ChangeIncidentStatusRequest>
{
    public ChangeIncidentStatusRequestValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.ResolutionSummary).MaximumLength(4000);
        RuleFor(x => x.FinalSummary).MaximumLength(4000);
        RuleFor(x => x.CancellationReason).MaximumLength(1000);
    }
}

public class AddResponderRequestValidator : AbstractValidator<AddResponderRequest>
{
    public AddResponderRequestValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Role).IsInEnum();
    }
}
