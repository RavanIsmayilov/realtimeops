using FluentValidation;

namespace RealtimeOps.Application.Runbooks;

public class CreateRunbookStepRequestValidator : AbstractValidator<CreateRunbookStepRequest>
{
    public CreateRunbookStepRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Instructions).NotEmpty().MaximumLength(4000);
    }
}

public class CreateRunbookRequestValidator : AbstractValidator<CreateRunbookRequest>
{
    public CreateRunbookRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleForEach(x => x.Steps).SetValidator(new CreateRunbookStepRequestValidator());
    }
}

public class UpdateRunbookRequestValidator : AbstractValidator<UpdateRunbookRequest>
{
    public UpdateRunbookRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleForEach(x => x.Steps).SetValidator(new CreateRunbookStepRequestValidator());
    }
}
