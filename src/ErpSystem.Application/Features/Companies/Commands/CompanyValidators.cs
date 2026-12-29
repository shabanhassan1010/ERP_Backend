using FluentValidation;

namespace ErpSystem.Application.Features.Companies.Commands;

// The rules are written once, and both commands use them with Include.
public class CompanyFieldsValidator : AbstractValidator<CompanyFields>
{
    public CompanyFieldsValidator()
    {
        // The lengths are those of the columns.
        RuleFor(x => x.Code)
            .Matches("^[A-Za-z0-9_-]{1,20}$").WithMessage("The code must be 1 to 20 English letters, digits, dashes or underscores.");
        RuleFor(x => x.NameEn)
            .NotEmpty().WithMessage("Enter the English name.")
            .MaximumLength(150);
        RuleFor(x => x.NameAr).MaximumLength(150);
    }
}

public class CreateCompanyCommandValidator : AbstractValidator<CreateCompanyCommand>
{
    public CreateCompanyCommandValidator() => Include(new CompanyFieldsValidator());
}

public class UpdateCompanyCommandValidator : AbstractValidator<UpdateCompanyCommand>
{
    public UpdateCompanyCommandValidator() => Include(new CompanyFieldsValidator());
}
