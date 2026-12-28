using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Domain.Identity;

namespace ErpSystem.Application.Interfaces;

public interface ISessionService
{
    // Call it only after the password was checked.
    Task<LoginResult> StartAsync(ApplicationUser user, CancellationToken cancellationToken);

    // Exchanges a refresh token for two new tokens, in the same session. null = another request used it a moment before us.
    Task<LoginResult?> ContinueAsync(RefreshToken current, CancellationToken cancellationToken);

    // Signs a login out everywhere at once: the access tokens and the refresh tokens.
    Task EndAllAsync(Guid userId);
}
