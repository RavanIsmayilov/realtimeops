using FluentValidation;

namespace RealtimeOps.Application.Reviews;

public class UpdateReviewContentRequestValidator : AbstractValidator<UpdateReviewContentRequest>
{
    public UpdateReviewContentRequestValidator()
    {
        RuleFor(x => x.ExecutiveSummary).MaximumLength(4000);
        RuleFor(x => x.CustomerImpact).MaximumLength(4000);
        RuleFor(x => x.DetectionAnalysis).MaximumLength(4000);
        RuleFor(x => x.ResponseAnalysis).MaximumLength(4000);
        RuleFor(x => x.RootCauseDescription).MaximumLength(4000);
        RuleFor(x => x.WhatWentWell).MaximumLength(4000);
        RuleFor(x => x.WhatWentPoorly).MaximumLength(4000);
    }
}

public class AddCorrectiveActionRequestValidator : AbstractValidator<AddCorrectiveActionRequest>
{
    public AddCorrectiveActionRequestValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1000);
    }
}
