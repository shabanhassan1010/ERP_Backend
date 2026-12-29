using FluentValidation;

namespace ErpSystem.Application.Features.Employees.Commands;

public class EmployeeFieldsValidator : AbstractValidator<EmployeeFields>
{
    public EmployeeFieldsValidator()
    {
        // The lengths are those of the columns.
        RuleFor(x => x.NameEn)
            .NotEmpty().WithMessage("Enter the English name.")
            .MaximumLength(150);
        RuleFor(x => x.NameAr).MaximumLength(150);

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("This is not an email address.")
            .MaximumLength(256)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));   // the email is optional

        RuleFor(x => x.JobTitleId).GreaterThan(0).WithMessage("Choose the job title.");
    }
}

public class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator()
    {
        Include(new EmployeeFieldsValidator());
        RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage("Choose the department.");
    }
}

public class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    public UpdateEmployeeCommandValidator() => Include(new EmployeeFieldsValidator());
}
