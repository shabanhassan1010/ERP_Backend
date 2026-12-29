using FluentValidation;

namespace ErpSystem.Application.Features.Users.CreateHrAdmin;

public class CreateHrAdminCommandValidator : AbstractValidator<CreateHrAdminCommand>
{
    public CreateHrAdminCommandValidator()
    {
        // No @, so a user name can never be the same as somebody's email. People sign in with both.
        RuleFor(x => x.UserName)
            .Matches("^[A-Za-z0-9._-]{3,30}$").WithMessage("The user name must be 3 to 30 letters, digits, dots, dashes or underscores.");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("This is not an email address.")
            .MaximumLength(256)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));   // the email is optional

        // The other password rules are in Identity.
        RuleFor(x => x.Password).NotEmpty().WithMessage("Enter a first password.");
    }
}
