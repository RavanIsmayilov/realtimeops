using FluentValidation;

namespace RealtimeOps.Application.Services;

public class CreateServiceRequestValidator : AbstractValidator<CreateServiceRequest>
{
    public CreateServiceRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Criticality).IsInEnum();
        RuleFor(x => x.RepositoryUrl).Must(BeAValidOptionalUrl).WithMessage("Repository URL must be a valid http(s) URL.");
        RuleFor(x => x.DocumentationUrl).Must(BeAValidOptionalUrl).WithMessage("Documentation URL must be a valid http(s) URL.");
        RuleFor(x => x.RunbookUrl).Must(BeAValidOptionalUrl).WithMessage("Runbook URL must be a valid http(s) URL.");
    }

    public static bool BeAValidOptionalUrl(string? value) =>
        string.IsNullOrWhiteSpace(value) || Domain.ValueObjects.HttpUrl.TryCreate(value, out _, out _);
}

public class UpdateServiceRequestValidator : AbstractValidator<UpdateServiceRequest>
{
    public UpdateServiceRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Criticality).IsInEnum();
        RuleFor(x => x.RepositoryUrl).Must(CreateServiceRequestValidator.BeAValidOptionalUrl).WithMessage("Repository URL must be a valid http(s) URL.");
        RuleFor(x => x.DocumentationUrl).Must(CreateServiceRequestValidator.BeAValidOptionalUrl).WithMessage("Documentation URL must be a valid http(s) URL.");
        RuleFor(x => x.RunbookUrl).Must(CreateServiceRequestValidator.BeAValidOptionalUrl).WithMessage("Runbook URL must be a valid http(s) URL.");
    }
}
