using ErpSystem.Application.Features.Users.DTOs;
using ErpSystem.Application.Interfaces;
using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Users;

// Closes a login: nobody can sign in with it, and every open session ends. For an admin who disables a login, and for an employee who leaves.
public class LoginCloser
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly LastAdminRule _lastAdminRule;

    public LoginCloser(IUnitOfWork unitOfWork, LastAdminRule lastAdminRule)
    {
        _unitOfWork = unitOfWork;
        _lastAdminRule = lastAdminRule;
    }

    // Call it inside a transaction, after WaitForOtherAdminChangesAsync.
    public async Task CloseAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetAsync(userId, cancellationToken);
        if (user is null || user.Status == LoginStatus.Disabled)
            return;
        if (user.Roles.Contains(nameof(AppRole.SystemAdmin)))
            await _lastAdminRule.CheckAnotherRemainsAsync(user.Id, cancellationToken);

        await _unitOfWork.Users.DisableAsync(user.Id);
        await _unitOfWork.Users.ChangeSecurityStampAsync(user.Id);    // the access tokens
        await _unitOfWork.RefreshTokens.RevokeAllAsync(user.Id);      // the refresh tokens
    }
}
