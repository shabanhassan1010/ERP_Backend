#region
using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Identity;
#endregion

namespace ErpSystem.Application.Features.Auth;

// Everything about a session: start it, continue it, end it. A session = the tokens of one device since one password sign-in.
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
        var result = await CreateTokensAsync(user, _timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task<LoginResult?> ContinueAsync(RefreshToken current, CancellationToken cancellationToken)
    {
        // The start of the session is copied, not set to now. That is how the 12 hours are kept.
        var result = await CreateTokensAsync(current.User, current.SessionStartedAt, cancellationToken);

        // Together or nothing: the old token is used, and the new one is saved. If only the first happened, the person would be signed out.
        var isOurs = false;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            isOurs = await _unitOfWork.RefreshTokens.TryUseAsync(current.Id, result.RefreshToken.TokenHash);
            if (isOurs)
                await _unitOfWork.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

        return isOurs ? result : null;
    }

    public async Task EndAllAsync(Guid userId)
    {
        // CancellationToken.None: closing the page must not stop it.
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await _unitOfWork.Users.ChangeSecurityStampAsync(userId);    // the access tokens
            await _unitOfWork.RefreshTokens.RevokeAllAsync(userId);      // the refresh tokens
        }, CancellationToken.None);
    }

    #region Private Methods
    // Makes the two tokens and adds the row. The caller saves.
    private async Task<LoginResult> CreateTokensAsync(ApplicationUser user, DateTime sessionStartedAt, CancellationToken cancellationToken)
    {
        // 1. The two tokens.
        var roles = await _unitOfWork.Users.GetRolesAsync(user);
        var employeeId = await _unitOfWork.Users.GetEmployeeIdAsync(user.Id, cancellationToken);
        var accessToken = _tokenService.CreateAccessToken(user, employeeId, roles);
        var refreshToken = _tokenService.CreateRefreshToken(sessionStartedAt);

        // 2. The row has the hash of the refresh token. The access token is not saved anywhere.
        _unitOfWork.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshToken.TokenHash,
            ExpiresAt = refreshToken.ExpiresAt,
            SessionStartedAt = sessionStartedAt,
            CreatedAt = _timeProvider.GetUtcNow().UtcDateTime
        });

        var response = new LoginResponse
        {
            AccessToken = accessToken.Token,
            AccessTokenExpiresAt = accessToken.ExpiresAt,
            MustChangePassword = user.MustChangePassword
        };
        return new LoginResult(response, refreshToken);
    }
    #endregion
}
