#region
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Exceptions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Users.ResetPassword;

public class ResetPasswordCommandHandler : IRequestHandler<ResetPasswordCommand, UserResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<ResetPasswordCommandHandler> _logger;
    #endregion

    #region Constructor
    public ResetPasswordCommandHandler(IUnitOfWork unitOfWork, ICurrentUser currentUser, ILogger<ResetPasswordCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    public async Task<UserResponse> Handle(ResetPasswordCommand request, CancellationToken cancellationToken)
    {
        // 1. Not for themselves. Change password asks for the current one, so an open PC is not enough to take the login of an admin.
        if (request.UserId == _currentUser.UserId)
            throw new BusinessException("To change your own password, use Change password.");

        var user = await _unitOfWork.Users.FindByIdAsync(request.UserId)
            ?? throw new NotFoundException("This login does not exist.");

        // 2. Together or nothing: the new password, and the end of every open session.
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var failedRules = await _unitOfWork.Users.ResetPasswordAsync(user, request.Password);
            if (failedRules.Count > 0)
                throw new ValidationException(failedRules.Select(rule => new ValidationFailure(nameof(request.Password), rule)));

            await _unitOfWork.RefreshTokens.RevokeAllAsync(user.Id);
        }, cancellationToken);

        // Who and for whom. The password itself is never written to the log.
        _logger.LogInformation("The password of login {UserId} was reset by login {AdminId}.", user.Id, _currentUser.UserId);
        return (await _unitOfWork.Users.GetAsync(user.Id, cancellationToken))!;
    }
}
