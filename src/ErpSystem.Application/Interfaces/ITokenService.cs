using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Domain.Identity;

namespace ErpSystem.Application.Interfaces;

public interface ITokenService
{
    AccessTokenResult CreateAccessToken(ApplicationUser user, int? employeeId, IList<string> roles);

    // sessionStartedAt = the time of the password sign-in. The new token never lives past the end of that session.
    RefreshTokenResult CreateRefreshToken(DateTime sessionStartedAt);
}
