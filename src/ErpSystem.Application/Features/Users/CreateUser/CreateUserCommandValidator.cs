using FluentValidation;

namespace ErpSystem.Application.Features.Users.CreateUser;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        Include(new LoginFieldsValidator());
        RuleFor(x => x.EmployeeId).GreaterThan(0).WithMessage("Choose the employee.");
    }
}
