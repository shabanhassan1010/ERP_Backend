using MediatR;

namespace ErpSystem.Application.Features.Auth.Commands.Login;

public class LoginCommand : IRequest<LoginResult>
{
    public string UserNameOrEmail { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
