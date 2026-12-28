#region
using ErpSystem.Application.Features.Auth.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Identity;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Auth.Commands.Login;

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResult>
{
    // One message for every reason, so an outsider can't learn which user names exist or that a password was right.
    public const string RefusedMessage = "You can't sign in. Check your user name or email, and your password. After 5 wrong tries, wait 5 minutes or ask the system admin.";

    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly TimeProvider _timeProvider;   // the clock. Tests can move it
    private readonly ILogger<LoginCommandHandler> _logger;
    #endregion

    #region Constructor
    public LoginCommandHandler(IUnitOfWork unitOfWork, ITokenService tokenService, TimeProvider timeProvider, ILogger<LoginCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _timeProvider = timeProvider;
        _logger = logger;
    }
    #endregion

    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    { 
        var now = _timeProvider.GetUtcNow();     // get the time once, so the access token and refresh token have the same start time

        // 1. Find the login and check the password. Both happen for every try, so every refusal takes about the same time.
        var user = await _unitOfWork.Users.FindByUserNameOrEmailAsync(request.UserNameOrEmail.Trim());
        var passwordIsCorrect = await _unitOfWork.Users.CheckPasswordAsync(user, request.Password);

        // 2. The reasons to refuse. The log has the real reason; the person gets the one message.
        if (user is null)
        {
            // What was typed is not logged: people sometimes type their password in the user name box.
            _logger.LogWarning("Sign-in refused: no such login.");
            throw new AuthenticationFailedException(RefusedMessage);
        }

        // If Account locked or disabled
        if (user.LockoutEnd > now)
        {
            _logger.LogWarning("Sign-in refused: login {UserId} is locked or disabled.", user.Id);
            throw new AuthenticationFailedException(RefusedMessage);
        }

        if (!passwordIsCorrect)
        {
            await _unitOfWork.Users.RecordWrongPasswordAsync(user.Id);
            _logger.LogWarning("Sign-in refused: wrong password for login {UserId}.", user.Id);
            throw new AuthenticationFailedException(RefusedMessage);
        }

        // 3. Correct: the count of wrong tries starts again from 0.
        if (user.AccessFailedCount > 0)
            await _unitOfWork.Users.ClearWrongPasswordsAsync(user.Id);

        // 4. The two tokens.
        var roles = await _unitOfWork.Users.GetRolesAsync(user);
        var employeeId = await _unitOfWork.Users.GetEmployeeIdAsync(user.Id, cancellationToken);
        var accessToken = _tokenService.CreateAccessToken(user, employeeId, roles);
        var refreshToken = _tokenService.CreateRefreshToken(now.UtcDateTime);

        // 5. Save the hash of the refresh token. The access token is not saved anywhere.
        _unitOfWork.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshToken.TokenHash,
            ExpiresAt = refreshToken.ExpiresAt,
            SessionStartedAt = now.UtcDateTime,
            CreatedAt = now.UtcDateTime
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
