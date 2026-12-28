#region
using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Identity;
#endregion

namespace ErpSystem.Application.Features.Auth;

// Starts a session: the two tokens, and the row of the refresh token. Used by sign-in and by change password.
public class SessionService : ISessionService
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _timeProvider;   // the clock. Tests can move it
    #endregion

    #region Constructor
    public SessionService(IUnitOfWork unitOfWork, ITokenService tokenService, TimeProvider timeProvider)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _timeProvider = timeProvider;
    }
    #endregion

    public async Task<LoginResult> StartAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow().UtcDateTime;   // get the time once, so the session and its row have the same start time

        // 1. The two tokens.
        var roles = await _unitOfWork.Users.GetRolesAsync(user);
        var employeeId = await _unitOfWork.Users.GetEmployeeIdAsync(user.Id, cancellationToken);
        var accessToken = _tokenService.CreateAccessToken(user, employeeId, roles);
        var refreshToken = _tokenService.CreateRefreshToken(now);

        // 2. Save the hash of the refresh token. The access token is not saved anywhere.
        _unitOfWork.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshToken.TokenHash,
            ExpiresAt = refreshToken.ExpiresAt,
            SessionStartedAt = now,
            CreatedAt = now
        });
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new LoginResponse
        {
            AccessToken = accessToken.Token,
            AccessTokenExpiresAt = accessToken.ExpiresAt,
            MustChangePassword = user.MustChangePassword
        };
        return new LoginResult(response, refreshToken);
    }
}
