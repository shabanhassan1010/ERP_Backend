using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Domain.Identity;

namespace ErpSystem.Application.Interfaces;

public interface ITokenService
{
    AccessTokenResult CreateAccessToken(ApplicationUser user, int? employeeId, IList<string> roles);

    // False = the password, the roles or the login changed after this token was made, so the token is not accepted any more.
    bool IsCurrentStamp(string? stampInToken, string? securityStamp);

    // sessionStartedAt = the time of the password sign-in. The new token never lives past the end of that session.
    RefreshTokenResult CreateRefreshToken(DateTime sessionStartedAt);

    // The database has only the hash, so a token from the cookie is hashed first and then searched for.
    string HashRefreshToken(string token);
}
