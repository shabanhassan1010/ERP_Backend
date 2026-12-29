#region
using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Exceptions;
using MediatR;
using Microsoft.Extensions.Logging;
#endregion

namespace ErpSystem.Application.Features.Users.DisableUser;

public class DisableUserCommandHandler :
    IRequestHandler<DisableUserCommand, UserResponse>,
    IRequestHandler<EnableUserCommand, UserResponse>
{
    #region Fields
    private readonly IUnitOfWork _unitOfWork;
    private readonly LastAdminRule _lastAdminRule;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<DisableUserCommandHandler> _logger;
    #endregion

    #region Constructor
    public DisableUserCommandHandler(IUnitOfWork unitOfWork, LastAdminRule lastAdminRule, ICurrentUser currentUser, ILogger<DisableUserCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _lastAdminRule = lastAdminRule;
        _currentUser = currentUser;
        _logger = logger;
    }
    #endregion

    public async Task<UserResponse> Handle(DisableUserCommand request, CancellationToken cancellationToken)
    {
        if (request.Id == _currentUser.UserId)
            throw new BusinessException("You can't disable your own login.");

        // Together or nothing: the login is closed, and every open session ends.
        await _unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            await _unitOfWork.Users.WaitForOtherAdminChangesAsync(cancellationToken);

            var user = await GetUserAsync(request.Id, cancellationToken);
            if (user.Status == LoginStatus.Disabled)
                return;
            if (user.Roles.Contains(nameof(AppRole.SystemAdmin)))
                await _lastAdminRule.CheckAnotherRemainsAsync(user.Id, cancellationToken);

            await _unitOfWork.Users.DisableAsync(user.Id);
            await _unitOfWork.Users.ChangeSecurityStampAsync(user.Id);    // the access tokens
            await _unitOfWork.RefreshTokens.RevokeAllAsync(user.Id);      // the refresh tokens
        }, cancellationToken);

        _logger.LogInformation("Login {UserId} was disabled by login {AdminId}.", request.Id, _currentUser.UserId);
        return await GetUserAsync(request.Id, cancellationToken);
    }

    public async Task<UserResponse> Handle(EnableUserCommand request, CancellationToken cancellationToken)
    {
        var user = await GetUserAsync(request.Id, cancellationToken);

        // Somebody who left the company must not come back by a click.
        if (user.EmployeeId is not null)
        {
            var employee = await _unitOfWork.Employees.GetAsync(user.EmployeeId.Value, cancellationToken);
            if (employee is null || !employee.IsActive)
                throw new BusinessException("This employee is not active any more, so the login stays disabled.");
        }

        // The password and the roles did not change, so the person signs in as before.
        await _unitOfWork.Users.EnableAsync(user.Id);

        _logger.LogInformation("Login {UserId} was enabled by login {AdminId}.", user.Id, _currentUser.UserId);
        return await GetUserAsync(user.Id, cancellationToken);
    }

    #region Private Methods
    private async Task<UserResponse> GetUserAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _unitOfWork.Users.GetAsync(id, cancellationToken)
            ?? throw new NotFoundException("This login does not exist.");
    }
    #endregion
}
