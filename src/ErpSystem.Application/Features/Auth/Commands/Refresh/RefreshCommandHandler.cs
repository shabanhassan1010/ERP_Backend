#region
using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Identity;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Auth.Commands.Refresh;

public class RefreshCommandHandler : IRequestHandler<RefreshCommand, LoginResult>
{
    // The same words for every reason, so somebody with a stolen token learns nothing.
    public const string RefusedMessage = "Your session has ended. Sign in again.";

    // Two tabs of one browser share the cookie, so they can send the same token together. The second one is not a thief.
    private static readonly TimeSpan TwoTabsTime = TimeSpan.FromSeconds(30);

    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly ISessionService _sessionService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RefreshCommandHandler> _logger;
    #endregion

    #region Constructor
    public RefreshCommandHandler(IUnitOfWork unitOfWork, ITokenService tokenService, ISessionService sessionService,
                                 TimeProvider timeProvider, ILogger<RefreshCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _sessionService = sessionService;
        _timeProvider = timeProvider;
        _logger = logger;
    }
    #endregion

    public async Task<LoginResult> Handle(RefreshCommand request, CancellationToken cancellationToken)
    {
        // 1. Find it.
        if (string.IsNullOrEmpty(request.RefreshToken))
            throw new AuthenticationFailedException(RefusedMessage);

        var hash = _tokenService.HashRefreshToken(request.RefreshToken);
        var current = await _unitOfWork.RefreshTokens.FindByHashAsync(hash, cancellationToken)
            ?? throw new AuthenticationFailedException(RefusedMessage);

        // 2. It was used before. Before the check of the time, because an old stolen token is a warning even after it ended.
        if (current.IsRevoked)
        {
            if (await IsStolenAsync(current, cancellationToken))
            {
                _logger.LogWarning("A used refresh token came back for login {UserId}. All its sessions were ended.", current.UserId);
                await _sessionService.EndAllAsync(current.UserId);
            }
            throw new AuthenticationFailedException(RefusedMessage);
        }

        // 3. 3 hours without use, or 12 hours in all. ExpiresAt already has the nearer of the two.
        if (current.ExpiresAt <= _timeProvider.GetUtcNow().UtcDateTime)
            throw new AuthenticationFailedException(RefusedMessage);

        // 4. Exchange it. null = the other tab was faster by a moment. The screen tries once more, with the new cookie.
        return await _sessionService.ContinueAsync(current, cancellationToken)
            ?? throw new AuthenticationFailedException(RefusedMessage);
    }

    #region Private Methods
    private async Task<bool> IsStolenAsync(RefreshToken usedToken, CancellationToken cancellationToken)
    {
        // Ended by a sign-out or by a new password, not by a refresh. The other device of the same person does this, and it is no theft.
        if (usedToken.ReplacedByTokenHash is null)
            return false;

        // The new token was made at the moment when the old one was used. So its CreatedAt tells us when that was.
        var replacement = await _unitOfWork.RefreshTokens.FindByHashAsync(usedToken.ReplacedByTokenHash, cancellationToken);
        var usedAt = replacement?.CreatedAt ?? DateTime.MinValue;
        return _timeProvider.GetUtcNow().UtcDateTime - usedAt > TwoTabsTime;
    }
    #endregion
}
