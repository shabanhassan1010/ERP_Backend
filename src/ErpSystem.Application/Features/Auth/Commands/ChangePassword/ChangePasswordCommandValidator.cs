using FluentValidation;

namespace ErpSystem.Application.Features.Auth.Commands.ChangePassword;

// Only what can be seen in the form itself. The password rules (length, capital letter...) are in Identity, so they are written once.
public class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Enter your current password.")
            .MaximumLength(128).WithMessage("The password is too long.");

        RuleFor(x => x.NewPassword)
            .Cascade(CascadeMode.Stop)   // one message at a time
            .NotEmpty().WithMessage("Enter a new password.")
            .MaximumLength(128).WithMessage("The password is too long.")
            .NotEqual(x => x.CurrentPassword).WithMessage("The new password must be different from the current one.");

        RuleFor(x => x.ConfirmPassword)
            .Equal(x => x.NewPassword).WithMessage("The two new passwords are not the same.");
    }
}
