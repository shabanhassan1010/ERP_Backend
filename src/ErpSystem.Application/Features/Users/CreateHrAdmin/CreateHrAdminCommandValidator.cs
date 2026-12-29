using FluentValidation;

namespace ErpSystem.Application.Features.Users.CreateHrAdmin;

public class CreateHrAdminCommandValidator : AbstractValidator<CreateHrAdminCommand>
{
    public CreateHrAdminCommandValidator() => Include(new LoginFieldsValidator());
}
