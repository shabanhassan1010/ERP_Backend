using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Domain.Identity;

namespace ErpSystem.Application.Interfaces;

public interface ISessionService
{
    // Call it only after the password was checked.
    Task<LoginResult> StartAsync(ApplicationUser user, CancellationToken cancellationToken);
}
