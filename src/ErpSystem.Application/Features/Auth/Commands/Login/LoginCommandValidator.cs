using FluentValidation;

namespace ErpSystem.Application.Features.Auth.Commands.Login;

// The shape only. "Is the password right?" is a question for the handler.
public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.UserNameOrEmail)
            .NotEmpty().WithMessage("Enter your user name or email.")
            .MaximumLength(256).WithMessage("The user name or email is too long.");   // same length as the columns

        // The password rules are not checked here: they are for choosing a password, not for signing in.
        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Enter your password.")
            .MaximumLength(128).WithMessage("The password is too long.");
    }
}
