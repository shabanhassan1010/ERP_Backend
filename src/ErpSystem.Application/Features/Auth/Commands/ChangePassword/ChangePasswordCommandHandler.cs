#region
using ErpSystem.Application.Features.Auth.Commands.Login;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using ErpSystem.Domain.Identity;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Auth.Commands.ChangePassword;

public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommand, LoginResult>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISessionService _sessionService;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ChangePasswordCommandHandler> _logger;
    #endregion

    #region Constructor
    public ChangePasswordCommandHandler(IUnitOfWork unitOfWork, ISessionService sessionService, ICurrentUser currentUser,
                                        TimeProvider timeProvider, ILogger<ChangePasswordCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _sessionService = sessionService;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
        _logger = logger;
    }
    #endregion

    public async Task<LoginResult> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.FindByIdAsync(_currentUser.UserId)
            ?? throw new AuthenticationFailedException("Your session has ended. Sign in again.");

        // 1. Somebody typed this login's password wrong 5 times at the sign-in page. The open session goes on,
        //    but this form must wait too, or it could be used to go on guessing.
        if (user.LockoutEnd > _timeProvider.GetUtcNow())
            throw new BusinessException("There were too many wrong tries on your login. Wait 5 minutes, then try again.");

        // 2. The current password. An open PC is not enough to take the login of somebody.
        if (!await _unitOfWork.Users.CheckPasswordAsync(user, request.CurrentPassword))
            await RefuseWrongPasswordAsync(user);

        // 3. All of this together, or nothing: the new password, the end of the old sessions, and a new session for this device.
        LoginResult? result = null;
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var failedRules = await _unitOfWork.Users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (failedRules.Count > 0)
                throw new ValidationException(failedRules.Select(rule => new ValidationFailure(nameof(request.NewPassword), rule)));

            await _unitOfWork.RefreshTokens.RevokeAllAsync(user.Id);
            result = await _sessionService.StartAsync(user, cancellationToken);
        }, cancellationToken);

        _logger.LogInformation("Password changed for login {UserId}.", user.Id);
        return result!;
    }

    #region Private Methods
    // Always throws. The count is the same one as at sign-in: 5 wrong tries in both places together.
    private async Task RefuseWrongPasswordAsync(ApplicationUser user)
    {
        _logger.LogWarning("Change password refused: wrong current password for login {UserId}.", user.Id);

        var isLocked = await _unitOfWork.Users.RecordWrongPasswordAsync(user.Id);
        if (!isLocked)
            throw new BusinessException("The current password is not right.");

        // Probably not the owner. Sign this login out everywhere. CancellationToken.None: closing the page must not stop it.
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await _unitOfWork.Users.ChangeSecurityStampAsync(user.Id);
            await _unitOfWork.RefreshTokens.RevokeAllAsync(user.Id);
        }, CancellationToken.None);

        throw new AuthenticationFailedException("Too many wrong tries. You are signed out. Wait 5 minutes, then sign in again.");
    }
    #endregion
}
