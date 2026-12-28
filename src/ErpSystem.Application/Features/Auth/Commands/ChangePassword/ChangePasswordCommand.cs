using ErpSystem.Application.Features.Auth.Commands.Login;
using MediatR;

namespace ErpSystem.Application.Features.Auth.Commands.ChangePassword;

// The answer is the same as sign-in: new tokens, because the old ones stop with the old password.
public class ChangePasswordCommand : IRequest<LoginResult>
{
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}
