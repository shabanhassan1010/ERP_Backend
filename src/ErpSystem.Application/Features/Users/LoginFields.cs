using FluentValidation;

namespace ErpSystem.Application.Features.Users;

// What the admin types for every new login: for HR (without an employee) and for an employee.
public abstract class LoginFields
{
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Password { get; set; } = string.Empty;   // for the first sign-in only
}

public class LoginFieldsValidator : AbstractValidator<LoginFields>
{
    public LoginFieldsValidator()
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
