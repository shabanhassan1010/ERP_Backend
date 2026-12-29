using FluentValidation;

namespace ErpSystem.Application.Features.Departments.Commands;

public class DepartmentFieldsValidator : AbstractValidator<DepartmentFields>
{
    public DepartmentFieldsValidator()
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

public class CreateDepartmentCommandValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentCommandValidator()
    {
        Include(new DepartmentFieldsValidator());
        RuleFor(x => x.CompanyId).GreaterThan(0).WithMessage("Choose the company.");
    }
}

public class UpdateDepartmentCommandValidator : AbstractValidator<UpdateDepartmentCommand>
{
    public UpdateDepartmentCommandValidator() => Include(new DepartmentFieldsValidator());
}
