using FluentValidation;

namespace ErpSystem.Application.Features.Branches.Commands;

public class BranchFieldsValidator : AbstractValidator<BranchFields>
{
    public BranchFieldsValidator()
    {
        RuleFor(x => x.NameEn)
            .NotEmpty().WithMessage("Enter the English name.")
            .MaximumLength(150);
        RuleFor(x => x.NameAr).MaximumLength(150);
    }
}

public class CreateBranchCommandValidator : AbstractValidator<CreateBranchCommand>
{
    public CreateBranchCommandValidator()
    {
        Include(new BranchFieldsValidator());
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage("Choose the company.");
    }
}

public class UpdateBranchCommandValidator : AbstractValidator<UpdateBranchCommand>
{
    public UpdateBranchCommandValidator() => Include(new BranchFieldsValidator());
}
