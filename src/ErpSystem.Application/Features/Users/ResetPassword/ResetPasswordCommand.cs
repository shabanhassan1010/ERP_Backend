#region
using System.Text.Json.Serialization;
using ErpSystem.Application.Features.Users.DTOs;
using FluentValidation;
using MediatR;
#endregion

namespace ErpSystem.Application.Features.Users.ResetPassword;

// For a person who forgot the password. The admin types a new one, and the person changes it at the next sign-in.
public class ResetPasswordCommand : IRequest<UserResponse>
{
    [JsonIgnore]   // comes from the address, not from the body
    public Guid UserId { get; set; }
    public string Password { get; set; } = string.Empty;
}

public class ResetPasswordCommandValidator : AbstractValidator<ResetPasswordCommand>
{
    public ResetPasswordCommandValidator()
    {
        // The other password rules are in Identity.
        RuleFor(x => x.Password).NotEmpty().WithMessage("Enter a new password.");
    }
}
