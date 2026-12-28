#region
using System.Security.Cryptography;
using System.Text;
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Identity;
using ErpSystem.Infrastructure.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
#endregion

namespace ErpSystem.Infrastructure.Service;

public class TokenService : ITokenService
{
    #region Fields
    private readonly JwtSettings _settings;
    private readonly TimeProvider _timeProvider;
    #endregion

    #region Constructor
    public TokenService(IOptions<JwtSettings> settings, TimeProvider timeProvider)
    {
        _settings = settings.Value;
        _timeProvider = timeProvider;
    }
    #endregion

    #region Access token
    // The entrance card: who you are and your roles. The person can read what is inside it but can't change it, because it is signed.
    // Department, team and manager are not inside: they change during the day, so they are read from the database.
    public AccessTokenResult CreateAccessToken(ApplicationUser user, int? employeeId, IList<string> roles)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = now.AddMinutes(_settings.AccessTokenMinutes);

        var claims = new Dictionary<string, object>
        {
            ["sub"] = user.Id.ToString(),             // sub = subject: the user id
            ["jti"] = Guid.NewGuid().ToString(),      // a different number for each token
            ["role"] = roles.ToArray(),               // all the roles, not only the first

            // Changes with the password, the roles or a disabled login, so the server can stop an old token.
            // A hash of it, because the token can be read and Identity uses the real stamp in its own codes.
            ["stamp"] = Hash(user.SecurityStamp ?? string.Empty)
        };
        if (employeeId is not null)
            claims["employeeId"] = employeeId.Value;

        var key = new SymmetricSecurityKey(Convert.FromBase64String(_settings.SigningKey));
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _settings.Issuer,         // who made the token
            Audience = _settings.Audience,     // who it is made for
            Claims = claims,
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        });

        return new AccessTokenResult(token, expiresAt);
    }
    #endregion

    #region Stamp
    public bool IsCurrentStamp(string? stampInToken, string? securityStamp)
    {
        return stampInToken == Hash(securityStamp ?? string.Empty);
    }
    #endregion

    #region Refresh token
    public RefreshTokenResult CreateRefreshToken(DateTime sessionStartedAt)
    {
        // Random bytes that can't be guessed. A Guid is unique, but it is not made to be secret.
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));

        // The nearer of the two limits: 3 hours from now, or 12 hours from the sign-in.
        var idleEnd = _timeProvider.GetUtcNow().UtcDateTime.AddHours(_settings.SessionIdleHours);
        var sessionEnd = sessionStartedAt.AddHours(_settings.SessionMaxHours);
        var expiresAt = idleEnd < sessionEnd ? idleEnd : sessionEnd;

        return new RefreshTokenResult(token, Hash(token), expiresAt);
    }

    public string HashRefreshToken(string token)
    {
        return Hash(token);
    }
    #endregion

    #region Private Methods
    // SHA-256 is enough here because the token is long and random. Passwords are different: they use the slow hash of Identity.
    private static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
    #endregion
}
